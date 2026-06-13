using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.SharedKernel.ValueObjects;

namespace DVN.EOS.MetalAccounting.Domain;

/// <summary>
/// Immutable ledger entry. Once created, no field may ever change.
/// </summary>
public class MetalLedgerEntry : Entity<Guid>
{
    public TenantId TenantId { get; private set; } = default!;
    public MetalType MetalType { get; private set; }
    public decimal Karat { get; private set; }
    public decimal PurityFactor { get; private set; }
    public MetalMovementType MovementType { get; private set; }
    public decimal GrossWeightGrams { get; private set; }
    public decimal PureWeightGrams { get; private set; }

    /// <summary>
    /// Signed weight for balance calculation:
    /// Positive = inflow (Receipt, Return, Recovery, AdjustmentCredit)
    /// Negative = outflow (Issue, Loss, AdjustmentDebit)
    /// </summary>
    public decimal SignedPureWeight => MovementType switch
    {
        MetalMovementType.Receipt => PureWeightGrams,
        MetalMovementType.Return => PureWeightGrams,
        MetalMovementType.Recovery => PureWeightGrams,
        MetalMovementType.AdjustmentCredit => PureWeightGrams,
        MetalMovementType.Issue => -PureWeightGrams,
        MetalMovementType.Loss => -PureWeightGrams,
        MetalMovementType.AdjustmentDebit => -PureWeightGrams,
        MetalMovementType.TransferOut => -PureWeightGrams,
        MetalMovementType.TransferIn => PureWeightGrams,
        _ => 0
    };

    public string ReferenceType { get; private set; } = default!;
    public Guid ReferenceId { get; private set; }
    public UserId? ResponsibleEmployeeId { get; private set; }
    public UserId? AuthorizedBy { get; private set; }
    public string? Notes { get; private set; }
    public DateTimeOffset EntryAt { get; private set; }
    public UserId EnteredBy { get; private set; } = default!;

    // Phase 1 extensions
    /// <summary>Piece count — set for ReadyPiece movements (receipt/issue of finished pieces).</summary>
    public int? PieceCount { get; private set; }
    /// <summary>FK to inventory.InventoryLots — links this receipt entry to its GRN lot.</summary>
    public long? LotId { get; private set; }

    private MetalLedgerEntry() { }

    internal static MetalLedgerEntry Create(
        TenantId tenantId,
        MetalIdentity metalIdentity,
        MetalMovementType movementType,
        decimal grossWeightGrams,
        decimal purityFactor,
        decimal pureWeightGrams,
        string referenceType,
        Guid referenceId,
        UserId? responsibleEmployee,
        UserId enteredBy,
        string? notes,
        int? pieceCount = null,
        long? lotId = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            MetalType = metalIdentity.MetalType,
            Karat = metalIdentity.Karat,
            PurityFactor = purityFactor,
            MovementType = movementType,
            GrossWeightGrams = Math.Round(grossWeightGrams, 4),
            PureWeightGrams = Math.Round(pureWeightGrams, 4),
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            ResponsibleEmployeeId = responsibleEmployee,
            Notes = notes,
            EntryAt = DateTimeOffset.UtcNow,
            EnteredBy = enteredBy,
            PieceCount = pieceCount,
            LotId = lotId
        };
}

public enum MetalMovementType
{
    Receipt,
    Issue,
    Return,
    Recovery,
    Loss,
    AdjustmentCredit,
    AdjustmentDebit,
    TransferIn,
    TransferOut,
    Fixing
}
