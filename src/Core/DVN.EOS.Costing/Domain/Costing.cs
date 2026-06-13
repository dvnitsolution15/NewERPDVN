using DVN.EOS.Costing.Domain.Events;
using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.SharedKernel.ValueObjects;

namespace DVN.EOS.Costing.Domain;

public class Costing : AggregateRoot<Guid>
{
    private readonly List<CostingVersion> _versions = new();
    private readonly List<CostingScenario> _scenarios = new();

    public string CostingNumber { get; private set; } = default!;
    public Guid? RFQId { get; private set; }
    public Guid? DesignId { get; private set; }
    public int CurrentVersionNumber { get; private set; }
    public CostingStatus Status { get; private set; }
    public UserId? AssignedTo { get; private set; }
    public UserId? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public string? RejectionReason { get; private set; }

    public IReadOnlyList<CostingVersion> Versions => _versions.AsReadOnly();
    public IReadOnlyList<CostingScenario> Scenarios => _scenarios.AsReadOnly();

    public CostingVersion? ActiveVersion =>
        _versions.FirstOrDefault(v => v.VersionNumber == CurrentVersionNumber);

    private Costing() { }

    public static Costing Create(
        TenantId tenantId,
        string costingNumber,
        Guid? rfqId,
        Guid? designId,
        UserId createdBy)
    {
        var costing = new Costing
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CostingNumber = costingNumber,
            RFQId = rfqId,
            DesignId = designId,
            Status = CostingStatus.Draft,
            CurrentVersionNumber = 0
        };
        costing.SetCreated(createdBy);
        return costing;
    }

    public CostingVersion SaveVersion(
        int quantity,
        Money sellingPrice,
        IEnumerable<CostComponent> components,
        MetalRateSnapshot metalRateSnapshot,
        decimal targetMarginPct,
        decimal minimumMarginPct,
        UserId savedBy)
    {
        if (Status == CostingStatus.Approved)
            throw new InvalidOperationException("Approved costings cannot be modified. Create a new costing.");

        CurrentVersionNumber++;
        var version = CostingVersion.Create(
            Id, CurrentVersionNumber, quantity, sellingPrice, components,
            metalRateSnapshot, targetMarginPct, minimumMarginPct, savedBy);

        _versions.Add(version);
        Status = CostingStatus.Draft;
        SetUpdated(savedBy);

        if (version.MarginStatus == MarginStatus.Red)
            RaiseDomainEvent(new MarginBelowThresholdEvent(TenantId, Id, version.GrossMarginPct, minimumMarginPct));

        return version;
    }

    public void Submit(UserId submittedBy)
    {
        if (Status != CostingStatus.Draft)
            throw new InvalidOperationException("Only draft costings can be submitted for approval.");
        if (ActiveVersion is null)
            throw new InvalidOperationException("Cannot submit a costing with no saved version.");

        Status = CostingStatus.PendingApproval;
        SetUpdated(submittedBy);
        RaiseDomainEvent(new CostingSubmittedEvent(TenantId, Id, RFQId));
    }

    public void Approve(UserId approvedBy)
    {
        if (Status != CostingStatus.PendingApproval)
            throw new InvalidOperationException("Only costings pending approval can be approved.");

        Status = CostingStatus.Approved;
        ApprovedBy = approvedBy;
        ApprovedAt = DateTimeOffset.UtcNow;
        SetUpdated(approvedBy);
        RaiseDomainEvent(new CostingApprovedEvent(TenantId, Id, RFQId,
            ActiveVersion!.TotalCost, ActiveVersion.SellingPriceAmount, ActiveVersion.GrossMarginPct));
    }

    public void Reject(string reason, UserId rejectedBy)
    {
        if (Status != CostingStatus.PendingApproval)
            throw new InvalidOperationException("Only costings pending approval can be rejected.");

        Status = CostingStatus.Draft;
        RejectionReason = reason;
        SetUpdated(rejectedBy);
    }

    public CostingScenario CreateScenario(
        string scenarioName,
        string overrideParametersJson,
        Money scenarioTotalCost,
        Money scenarioSellingPrice,
        decimal scenarioMarginPct,
        UserId createdBy)
    {
        var scenario = CostingScenario.Create(Id, scenarioName, overrideParametersJson,
            scenarioTotalCost, scenarioSellingPrice, scenarioMarginPct, createdBy);
        _scenarios.Add(scenario);
        SetUpdated(createdBy);
        return scenario;
    }
}

public enum CostingStatus { Draft, PendingApproval, Approved, Rejected }
