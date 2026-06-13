using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Inventory.Domain;

public enum LotStatus { Open, Exhausted, Quarantine }

/// <summary>
/// A receipt batch — maps one GRN line to a traceable cost unit.
/// Enables FIFO and weighted-average costing per item.
/// </summary>
public class InventoryLot : Entity<long>
{
    public TenantId TenantId { get; private set; } = default!;
    public Guid ItemId { get; private set; }
    public string LotNumber { get; private set; } = default!;
    public DateTimeOffset ReceiptDate { get; private set; }
    public Guid? VendorId { get; private set; }

    // Source document — nullable for Opening Stock entries
    public Guid? GRNId { get; private set; }
    public int? GRNLineId { get; private set; }

    // Received quantities
    public decimal QtyReceived { get; private set; }
    public decimal WeightGramsReceived { get; private set; }
    public decimal WeightCaratsReceived { get; private set; }

    // Remaining (decremented on issue)
    public decimal RemainingQty { get; private set; }
    public decimal RemainingWeightGrams { get; private set; }
    public decimal RemainingWeightCarats { get; private set; }

    // Cost (locked at receipt)
    public decimal UnitCost { get; private set; }
    public string CostCurrency { get; private set; } = "USD";
    public InventoryCostUnit CostUnit { get; private set; }

    public LotStatus Status { get; private set; } = LotStatus.Open;
    public string? Notes { get; private set; }

    public UserId CreatedBy { get; private set; } = default!;
    public DateTimeOffset CreatedAt { get; private set; }

    private InventoryLot() { }

    public static InventoryLot Create(
        TenantId tenantId, Guid itemId, string lotNumber,
        decimal qty, decimal weightGrams, decimal weightCarats,
        decimal unitCost, string costCurrency, InventoryCostUnit costUnit,
        Guid? vendorId, Guid? grnId, int? grnLineId,
        UserId createdBy, string? notes = null)
    {
        return new InventoryLot
        {
            TenantId = tenantId,
            ItemId = itemId,
            LotNumber = lotNumber,
            ReceiptDate = DateTimeOffset.UtcNow,
            VendorId = vendorId,
            GRNId = grnId,
            GRNLineId = grnLineId,
            QtyReceived = qty,
            WeightGramsReceived = weightGrams,
            WeightCaratsReceived = weightCarats,
            RemainingQty = qty,
            RemainingWeightGrams = weightGrams,
            RemainingWeightCarats = weightCarats,
            UnitCost = unitCost,
            CostCurrency = costCurrency,
            CostUnit = costUnit,
            Status = LotStatus.Open,
            Notes = notes,
            CreatedBy = createdBy,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void ConsumeQty(decimal qty, decimal weightGrams, decimal weightCarats)
    {
        RemainingQty = Math.Max(0, RemainingQty - qty);
        RemainingWeightGrams = Math.Max(0, RemainingWeightGrams - weightGrams);
        RemainingWeightCarats = Math.Max(0, RemainingWeightCarats - weightCarats);
        if (RemainingQty == 0 && RemainingWeightGrams == 0)
            Status = LotStatus.Exhausted;
    }

    public void Quarantine(string reason)
    {
        Status = LotStatus.Quarantine;
        Notes = reason;
    }
}
