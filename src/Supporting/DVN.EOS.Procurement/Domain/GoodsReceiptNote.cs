using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Procurement.Domain;

public enum GRNStatus { Draft, Posted, Rejected }
public enum GRNInspectionResult { Pending, Passed, Failed, ConditionalPass }

/// <summary>
/// GRN posting is the single atomic trigger for:
/// lot creation + stock balance increment + metal/stone ledger entries.
/// Must post in a single DB transaction via IInventoryReceiptService.
/// </summary>
public class GoodsReceiptNote : AggregateRoot<Guid>
{
    private readonly List<GRNLine> _lines = new();

    public string GRNNumber { get; private set; } = default!;
    public Guid POId { get; private set; }
    public Guid VendorId { get; private set; }
    public DateOnly GRNDate { get; private set; }
    public GRNStatus Status { get; private set; } = GRNStatus.Draft;
    public GRNInspectionResult InspectionResult { get; private set; } = GRNInspectionResult.Pending;
    public Guid? QualityInspectionId { get; private set; }
    public string? Notes { get; private set; }

    public UserId? PostedBy { get; private set; }
    public DateTimeOffset? PostedAt { get; private set; }

    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();
    public IReadOnlyList<GRNLine> Lines => _lines.AsReadOnly();

    private GoodsReceiptNote() { }

    public static GoodsReceiptNote Create(TenantId tenantId, string grnNumber,
        Guid poId, Guid vendorId, DateOnly grnDate, UserId createdBy, string? notes = null)
    {
        var grn = new GoodsReceiptNote
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            GRNNumber = grnNumber,
            POId = poId,
            VendorId = vendorId,
            GRNDate = grnDate,
            Notes = notes,
            Status = GRNStatus.Draft
        };
        grn.SetCreated(createdBy);
        return grn;
    }

    public void AddLine(GRNLine line) => _lines.Add(line);

    public void SetInspectionResult(GRNInspectionResult result, Guid? qualityInspectionId = null)
    {
        InspectionResult = result;
        QualityInspectionId = qualityInspectionId;
    }

    public void Post(UserId postedBy)
    {
        if (Status != GRNStatus.Draft)
            throw new InvalidOperationException("GRN is already posted or rejected.");
        if (InspectionResult == GRNInspectionResult.Failed)
            throw new InvalidOperationException("Cannot post a GRN with a Failed inspection.");
        if (!_lines.Any())
            throw new InvalidOperationException("GRN has no lines.");
        Status = GRNStatus.Posted;
        PostedBy = postedBy;
        PostedAt = DateTimeOffset.UtcNow;
        SetUpdated(postedBy);
    }

    public void Reject(UserId by, string reason)
    {
        Status = GRNStatus.Rejected;
        Notes = reason;
        SetUpdated(by);
    }
}

public class GRNLine : Entity<Guid>
{
    public Guid GRNId { get; private set; }
    public Guid POLineId { get; private set; }
    public Guid ItemId { get; private set; }
    public decimal ReceivedQty { get; private set; }
    public decimal ReceivedWeightGrams { get; private set; }
    public decimal ReceivedWeightCarats { get; private set; }
    public decimal ActualUnitCost { get; private set; }
    public string CostUnit { get; private set; } = "PerPiece";
    public string CostCurrency { get; private set; } = "USD";

    // Set after posting (lot created by IInventoryReceiptService)
    public long? LotId { get; private set; }

    public void SetLotId(long lotId) => LotId = lotId;

    // Cost ceiling result
    public decimal? AnnexureCeiling { get; private set; }
    public bool CeilingBreached { get; private set; }
    public UserId? OverrideApprovedBy { get; private set; }
    public DateTimeOffset? OverrideApprovedAt { get; private set; }
    public string? OverrideReason { get; private set; }

    private GRNLine() { }

    public static GRNLine Create(
        Guid grnId, Guid poLineId, Guid itemId,
        decimal receivedQty, decimal receivedWeightGrams, decimal receivedWeightCarats,
        decimal actualUnitCost, string costUnit, string costCurrency,
        decimal? annexureCeiling = null)
    {
        var ceilingBreached = annexureCeiling.HasValue && actualUnitCost > annexureCeiling.Value;
        return new GRNLine
        {
            Id = Guid.NewGuid(),
            GRNId = grnId,
            POLineId = poLineId,
            ItemId = itemId,
            ReceivedQty = receivedQty,
            ReceivedWeightGrams = receivedWeightGrams,
            ReceivedWeightCarats = receivedWeightCarats,
            ActualUnitCost = actualUnitCost,
            CostUnit = costUnit,
            CostCurrency = costCurrency,
            AnnexureCeiling = annexureCeiling,
            CeilingBreached = ceilingBreached
        };
    }

    public void RecordCeilingOverride(UserId approvedBy, string reason)
    {
        OverrideApprovedBy = approvedBy;
        OverrideApprovedAt = DateTimeOffset.UtcNow;
        OverrideReason = reason;
    }
}
