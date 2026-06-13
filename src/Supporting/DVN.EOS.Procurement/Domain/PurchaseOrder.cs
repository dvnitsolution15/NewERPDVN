using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Procurement.Domain;

public enum POStatus { Draft, Sent, Acknowledged, PartiallyReceived, FullyReceived, Cancelled }

public class PurchaseOrder : AggregateRoot<Guid>
{
    private readonly List<PurchaseOrderLine> _lines = new();

    public string PONumber { get; private set; } = default!;
    public Guid VendorId { get; private set; }
    public Guid? PRId { get; private set; }
    public string Currency { get; private set; } = "USD";
    public decimal ExchangeRate { get; private set; } = 1m;
    public string? PaymentTerms { get; private set; }
    public string? DeliveryTerms { get; private set; }
    public DateOnly? ExpectedDeliveryDate { get; private set; }
    public POStatus Status { get; private set; } = POStatus.Draft;
    public decimal TotalValue { get; private set; }
    public string? Notes { get; private set; }

    // Cost ceiling audit trail
    public bool CostCeilingCheckPassed { get; private set; } = true;
    public UserId? CostCeilingOverrideBy { get; private set; }
    public DateTimeOffset? CostCeilingOverrideAt { get; private set; }
    public string? CostCeilingOverrideReason { get; private set; }

    public UserId? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }

    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();
    public IReadOnlyList<PurchaseOrderLine> Lines => _lines.AsReadOnly();

    private PurchaseOrder() { }

    public static PurchaseOrder Create(TenantId tenantId, string poNumber, Guid vendorId,
        Guid? prId, string currency, decimal exchangeRate, UserId createdBy,
        string? paymentTerms = null, string? deliveryTerms = null,
        DateOnly? expectedDeliveryDate = null, string? notes = null)
    {
        var po = new PurchaseOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            PONumber = poNumber,
            VendorId = vendorId,
            PRId = prId,
            Currency = currency,
            ExchangeRate = exchangeRate,
            PaymentTerms = paymentTerms,
            DeliveryTerms = deliveryTerms,
            ExpectedDeliveryDate = expectedDeliveryDate,
            Notes = notes,
            Status = POStatus.Draft
        };
        po.SetCreated(createdBy);
        return po;
    }

    public void AddLine(PurchaseOrderLine line)
    {
        _lines.Add(line);
        TotalValue = _lines.Sum(l => l.TotalCost);
    }

    public void RecordCeilingOverride(UserId overrideBy, string reason)
    {
        CostCeilingCheckPassed = false;
        CostCeilingOverrideBy = overrideBy;
        CostCeilingOverrideAt = DateTimeOffset.UtcNow;
        CostCeilingOverrideReason = reason;
    }

    public void Approve(UserId by)
    {
        if (Status != POStatus.Draft)
            throw new InvalidOperationException("Only Draft POs can be approved.");
        Status = POStatus.Sent;
        ApprovedBy = by;
        ApprovedAt = DateTimeOffset.UtcNow;
        SentAt = DateTimeOffset.UtcNow;
        SetUpdated(by);
    }

    public void MarkPartiallyReceived(UserId by) { Status = POStatus.PartiallyReceived; SetUpdated(by); }
    public void MarkFullyReceived(UserId by) { Status = POStatus.FullyReceived; SetUpdated(by); }
    public void Cancel(UserId by) { Status = POStatus.Cancelled; SetUpdated(by); }
}

public class PurchaseOrderLine : Entity<Guid>
{
    public Guid POId { get; private set; }
    public Guid? PRLineId { get; private set; }
    public Guid ItemId { get; private set; }
    public string Description { get; private set; } = default!;
    public decimal OrderedQty { get; private set; }
    public decimal OrderedWeightGrams { get; private set; }
    public decimal OrderedWeightCarats { get; private set; }
    public string UOM { get; private set; } = default!;
    public decimal UnitCost { get; private set; }
    public string CostUnit { get; private set; } = "PerPiece";
    public string CostCurrency { get; private set; } = "USD";
    public decimal TotalCost { get; private set; }
    public decimal ReceivedQty { get; private set; }
    public decimal ReceivedWeightGrams { get; private set; }
    public string LineStatus { get; private set; } = "Open";

    // Cost ceiling fields
    public decimal? AnnexureCeilingValue { get; private set; }
    public string? CeilingCurrency { get; private set; }
    public bool CeilingBreached { get; private set; }

    private PurchaseOrderLine() { }

    public static PurchaseOrderLine Create(
        Guid poId, Guid itemId, string description,
        decimal orderedQty, decimal orderedWeightGrams, decimal orderedWeightCarats, string uom,
        decimal unitCost, string costUnit, string costCurrency,
        Guid? prLineId = null, decimal? annexureCeiling = null, string? ceilingCurrency = null)
    {
        var line = new PurchaseOrderLine
        {
            Id = Guid.NewGuid(),
            POId = poId,
            PRLineId = prLineId,
            ItemId = itemId,
            Description = description,
            OrderedQty = orderedQty,
            OrderedWeightGrams = orderedWeightGrams,
            OrderedWeightCarats = orderedWeightCarats,
            UOM = uom,
            UnitCost = unitCost,
            CostUnit = costUnit,
            CostCurrency = costCurrency,
            TotalCost = unitCost * orderedQty,
            AnnexureCeilingValue = annexureCeiling,
            CeilingCurrency = ceilingCurrency,
            LineStatus = "Open"
        };
        if (annexureCeiling.HasValue)
            line.CeilingBreached = unitCost > annexureCeiling.Value;
        return line;
    }

    public void RecordReceipt(decimal qty, decimal weightGrams)
    {
        ReceivedQty += qty;
        ReceivedWeightGrams += weightGrams;
        LineStatus = ReceivedQty >= OrderedQty ? "Received" : "PartiallyReceived";
    }
}
