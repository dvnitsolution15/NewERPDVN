using DVN.EOS.MetalAccounting.Domain.Events;
using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.SharedKernel.ValueObjects;

namespace DVN.EOS.MetalAccounting.Domain;

/// <summary>
/// The Metal Ledger Aggregate. One instance per TenantId + MetalIdentity combination.
/// This aggregate is append-only — entries are never modified or deleted.
/// The balance is always calculated from the sum of all entries.
/// </summary>
public class MetalLedger : AggregateRoot<Guid>
{
    private readonly List<MetalLedgerEntry> _entries = new();

    public MetalIdentity MetalIdentity { get; private set; } = default!;
    public int EntryCount => _entries.Count;

    public IReadOnlyList<MetalLedgerEntry> Entries => _entries.AsReadOnly();

    public decimal ClosingPureWeightGrams => _entries.Sum(e => e.SignedPureWeight);

    private MetalLedger() { }

    public static MetalLedger Create(TenantId tenantId, MetalIdentity metalIdentity, UserId createdBy)
    {
        var ledger = new MetalLedger
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            MetalIdentity = metalIdentity
        };
        ledger.SetCreated(createdBy);
        return ledger;
    }

    public MetalLedgerEntry PostReceipt(
        decimal grossWeightGrams,
        string referenceType,
        Guid referenceId,
        UserId? responsibleEmployee,
        UserId enteredBy,
        string? notes = null)
    {
        var pureWeight = new PureWeight(grossWeightGrams, MetalIdentity.PurityFactor);
        return AppendEntry(MetalMovementType.Receipt, pureWeight, referenceType, referenceId,
            responsibleEmployee, enteredBy, notes);
    }

    // Phase 1 overload — receipt from GRN with explicit purity and lot traceability
    public MetalLedgerEntry PostReceipt(
        decimal grossWeightGrams,
        decimal purityFactor,
        decimal pureWeightGrams,
        string referenceType,
        Guid referenceId,
        UserId? responsibleEmployee,
        UserId enteredBy,
        string? notes = null,
        long? lotId = null)
    {
        var entry = MetalLedgerEntry.Create(
            TenantId, MetalIdentity, MetalMovementType.Receipt,
            grossWeightGrams, purityFactor, pureWeightGrams,
            referenceType, referenceId, responsibleEmployee, enteredBy, notes,
            pieceCount: null, lotId: lotId);
        _entries.Add(entry);
        SetUpdated(enteredBy);
        return entry;
    }

    public MetalLedgerEntry PostIssueToProduction(
        decimal grossWeightGrams,
        Guid productionOrderId,
        UserId issuedTo,
        UserId enteredBy,
        string? notes = null)
    {
        var pureWeight = new PureWeight(grossWeightGrams, MetalIdentity.PurityFactor);
        ValidateSufficientBalance(pureWeight.PureWeightGrams);
        var entry = AppendEntry(MetalMovementType.Issue, pureWeight, "ProductionOrder",
            productionOrderId, issuedTo, enteredBy, notes);
        RaiseDomainEvent(new MetalIssuedToProductionEvent(TenantId, MetalIdentity,
            pureWeight.PureWeightGrams, productionOrderId));
        return entry;
    }

    public MetalLedgerEntry PostReturnFromProduction(
        decimal grossWeightGrams,
        Guid productionOrderId,
        UserId returnedBy,
        UserId enteredBy,
        string? notes = null)
    {
        var pureWeight = new PureWeight(grossWeightGrams, MetalIdentity.PurityFactor);
        var entry = AppendEntry(MetalMovementType.Return, pureWeight, "ProductionOrder",
            productionOrderId, returnedBy, enteredBy, notes);
        RaiseDomainEvent(new MetalReturnedFromProductionEvent(TenantId, MetalIdentity,
            pureWeight.PureWeightGrams, productionOrderId));
        return entry;
    }

    public MetalLedgerEntry PostRecovery(
        decimal grossScrapWeightGrams,
        decimal recoveryRatePct,
        string referenceType,
        Guid referenceId,
        UserId enteredBy,
        string? notes = null)
    {
        var pureRecovered = Math.Round(grossScrapWeightGrams * (recoveryRatePct / 100m) * MetalIdentity.PurityFactor, 4);
        var pureWeight = new PureWeight(grossScrapWeightGrams, MetalIdentity.PurityFactor);
        // Override pure weight to use recovery rate
        var entry = AppendEntryWithCustomPure(MetalMovementType.Recovery,
            grossScrapWeightGrams, pureRecovered, referenceType, referenceId, enteredBy, notes);
        RaiseDomainEvent(new MetalRecoveryRecordedEvent(TenantId, MetalIdentity, pureRecovered, referenceId));
        return entry;
    }

    public MetalLedgerEntry PostLoss(
        decimal grossLossGrams,
        string referenceType,
        Guid referenceId,
        UserId authorizedBy,
        UserId enteredBy,
        bool isExcess = false,
        string? notes = null)
    {
        var pureWeight = new PureWeight(grossLossGrams, MetalIdentity.PurityFactor);
        var entry = AppendEntry(MetalMovementType.Loss, pureWeight, referenceType,
            referenceId, authorizedBy, enteredBy, notes);
        RaiseDomainEvent(new MetalLossRecordedEvent(TenantId, MetalIdentity,
            pureWeight.PureWeightGrams, isExcess));
        return entry;
    }

    public MetalLedgerEntry PostAdjustment(
        decimal adjustmentGrams,
        bool isDebit,
        string reason,
        UserId authorizedBy,
        UserId enteredBy)
    {
        if (isDebit) ValidateSufficientBalance(adjustmentGrams);
        var pureWeight = new PureWeight(Math.Abs(adjustmentGrams), MetalIdentity.PurityFactor);
        var movementType = isDebit ? MetalMovementType.AdjustmentDebit : MetalMovementType.AdjustmentCredit;
        var entry = AppendEntry(movementType, pureWeight, "Adjustment",
            Guid.Empty, authorizedBy, enteredBy, reason);
        RaiseDomainEvent(new MetalAdjustmentPostedEvent(TenantId, MetalIdentity,
            isDebit ? -pureWeight.PureWeightGrams : pureWeight.PureWeightGrams, reason));
        return entry;
    }

    public (decimal Issued, decimal Returned, decimal InProduct, decimal Recovered, decimal Loss, decimal AllowableLoss, decimal ExcessLoss)
        GetProductionOrderBalance(Guid productionOrderId, decimal standardLossGrams)
    {
        var orderEntries = _entries.Where(e =>
            e.ReferenceType == "ProductionOrder" && e.ReferenceId == productionOrderId).ToList();

        var issued = orderEntries.Where(e => e.MovementType == MetalMovementType.Issue)
            .Sum(e => e.GrossWeightGrams);
        var returned = orderEntries.Where(e => e.MovementType == MetalMovementType.Return)
            .Sum(e => e.GrossWeightGrams);
        var recovered = orderEntries.Where(e => e.MovementType == MetalMovementType.Recovery)
            .Sum(e => e.PureWeightGrams);

        // Loss = Issued - Returned - (weight of finished product must come from MES)
        // For now: Loss = Issued - Returned - Recovered
        var computedLoss = issued - returned - recovered;
        var excessLoss = Math.Max(0, computedLoss - standardLossGrams);

        return (issued, returned, 0, recovered, computedLoss, standardLossGrams, excessLoss);
    }

    private void ValidateSufficientBalance(decimal requiredPureGrams)
    {
        var currentBalance = ClosingPureWeightGrams;
        if (currentBalance < requiredPureGrams)
        {
            RaiseDomainEvent(new NegativeMetalBalanceDetectedEvent(
                TenantId, MetalIdentity, requiredPureGrams, currentBalance));
            throw new InvalidOperationException(
                $"Insufficient {MetalIdentity.KaratLabel} balance. " +
                $"Required: {requiredPureGrams:F4}g pure, Available: {currentBalance:F4}g pure.");
        }
    }

    private MetalLedgerEntry AppendEntry(
        MetalMovementType movementType,
        PureWeight pureWeight,
        string referenceType,
        Guid referenceId,
        UserId? responsibleEmployee,
        UserId enteredBy,
        string? notes)
    {
        var entry = MetalLedgerEntry.Create(
            TenantId, MetalIdentity, movementType,
            pureWeight.GrossWeightGrams, MetalIdentity.PurityFactor, pureWeight.PureWeightGrams,
            referenceType, referenceId, responsibleEmployee, enteredBy, notes);
        _entries.Add(entry);
        SetUpdated(enteredBy);
        return entry;
    }

    private MetalLedgerEntry AppendEntryWithCustomPure(
        MetalMovementType movementType,
        decimal grossWeightGrams,
        decimal customPureWeightGrams,
        string referenceType,
        Guid referenceId,
        UserId enteredBy,
        string? notes)
    {
        var entry = MetalLedgerEntry.Create(
            TenantId, MetalIdentity, movementType,
            grossWeightGrams, MetalIdentity.PurityFactor, customPureWeightGrams,
            referenceType, referenceId, null, enteredBy, notes);
        _entries.Add(entry);
        SetUpdated(enteredBy);
        return entry;
    }
}
