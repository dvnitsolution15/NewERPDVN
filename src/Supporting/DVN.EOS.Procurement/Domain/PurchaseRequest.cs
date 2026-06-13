using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Procurement.Domain;

public enum PRStatus { Draft, Submitted, Approved, Rejected, Converted }
public enum PRPriority { Low, Normal, High, Urgent }

public class PurchaseRequest : AggregateRoot<Guid>
{
    private readonly List<PurchaseRequestLine> _lines = new();

    public string PRNumber { get; private set; } = default!;
    public string Department { get; private set; } = default!;
    public PRPriority Priority { get; private set; } = PRPriority.Normal;
    public PRStatus Status { get; private set; } = PRStatus.Draft;
    public UserId? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public string? Notes { get; private set; }

    public IReadOnlyList<PurchaseRequestLine> Lines => _lines.AsReadOnly();

    private PurchaseRequest() { }

    public static PurchaseRequest Create(TenantId tenantId, string prNumber,
        string department, PRPriority priority, UserId createdBy, string? notes = null)
    {
        var pr = new PurchaseRequest
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            PRNumber = prNumber,
            Department = department,
            Priority = priority,
            Notes = notes,
            Status = PRStatus.Draft
        };
        pr.SetCreated(createdBy);
        return pr;
    }

    public void AddLine(PurchaseRequestLine line) => _lines.Add(line);

    public void Submit(UserId by) { Status = PRStatus.Submitted; SetUpdated(by); }

    public void Approve(UserId by)
    {
        if (Status != PRStatus.Submitted)
            throw new InvalidOperationException("Only submitted PRs can be approved.");
        Status = PRStatus.Approved;
        ApprovedBy = by;
        ApprovedAt = DateTimeOffset.UtcNow;
        SetUpdated(by);
    }

    public void Reject(UserId by, string reason)
    {
        Status = PRStatus.Rejected;
        Notes = reason;
        SetUpdated(by);
    }

    public void MarkConverted(UserId by) { Status = PRStatus.Converted; SetUpdated(by); }
}

public class PurchaseRequestLine : Entity<Guid>
{
    public Guid PRId { get; private set; }
    public Guid ItemId { get; private set; }
    public string Description { get; private set; } = default!;
    public decimal RequiredQty { get; private set; }
    public decimal RequiredWeightGrams { get; private set; }
    public decimal RequiredWeightCarats { get; private set; }
    public string UOM { get; private set; } = default!;
    public DateOnly? RequiredByDate { get; private set; }
    // Linked to auto-generated shortfall
    public int? SalesOrderId { get; private set; }
    public Guid? ProductionOrderId { get; private set; }
    public Guid? SuggestedVendorId { get; private set; }
    public decimal? EstimatedUnitCost { get; private set; }
    public string? CostCurrency { get; private set; }
    public string Status { get; private set; } = "Open";

    private PurchaseRequestLine() { }

    public static PurchaseRequestLine Create(
        Guid prId, Guid itemId, string description,
        decimal qty, decimal weightGrams, decimal weightCarats, string uom,
        DateOnly? requiredByDate = null, int? salesOrderId = null,
        Guid? productionOrderId = null, Guid? suggestedVendorId = null,
        decimal? estimatedUnitCost = null, string? costCurrency = null)
    {
        return new PurchaseRequestLine
        {
            Id = Guid.NewGuid(),
            PRId = prId,
            ItemId = itemId,
            Description = description,
            RequiredQty = qty,
            RequiredWeightGrams = weightGrams,
            RequiredWeightCarats = weightCarats,
            UOM = uom,
            RequiredByDate = requiredByDate,
            SalesOrderId = salesOrderId,
            ProductionOrderId = productionOrderId,
            SuggestedVendorId = suggestedVendorId,
            EstimatedUnitCost = estimatedUnitCost,
            CostCurrency = costCurrency,
            Status = "Open"
        };
    }
}
