using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Inventory.Domain;

public class StockBalance : Entity<Guid>
{
    public TenantId TenantId { get; private set; } = default!;
    public Guid ItemId { get; private set; }
    public Guid LocationId { get; private set; }

    // ── On-hand quantities ───────────────────────────────────
    public decimal CurrentQty { get; private set; }
    public decimal CurrentWeightGrams { get; private set; }
    public decimal CurrentWeightCarats { get; private set; }
    public decimal CurrentPureGrams { get; private set; }

    // ── Reserved (allocated to sales orders, not yet issued) ─
    public decimal ReservedQty { get; private set; }
    public decimal ReservedWeightGrams { get; private set; }
    public decimal ReservedWeightCarats { get; private set; }
    public decimal ReservedPureGrams { get; private set; }

    // ── Available = Current − Reserved (computed) ────────────
    public decimal AvailableQty => CurrentQty - ReservedQty;
    public decimal AvailableWeightGrams => CurrentWeightGrams - ReservedWeightGrams;
    public decimal AvailableWeightCarats => CurrentWeightCarats - ReservedWeightCarats;
    public decimal AvailablePureGrams => CurrentPureGrams - ReservedPureGrams;

    public decimal AverageCost { get; private set; }
    public DateTimeOffset LastUpdatedAt { get; private set; }

    // Optimistic concurrency — SQL Server rowversion
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private StockBalance() { }

    public static StockBalance Create(TenantId tenantId, Guid itemId, Guid locationId) =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ItemId = itemId,
            LocationId = locationId,
            LastUpdatedAt = DateTimeOffset.UtcNow
        };

    public void IncrementOnReceipt(decimal qty, decimal weightGrams, decimal weightCarats,
        decimal pureGrams, decimal lotUnitCost)
    {
        var oldTotalCost = CurrentQty * AverageCost;
        var newTotalCost = qty * lotUnitCost;
        var newTotalQty = CurrentQty + qty;

        CurrentQty += qty;
        CurrentWeightGrams += weightGrams;
        CurrentWeightCarats += weightCarats;
        CurrentPureGrams += pureGrams;

        // Weighted-average cost update
        AverageCost = newTotalQty > 0 ? (oldTotalCost + newTotalCost) / newTotalQty : lotUnitCost;
        LastUpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Reserve(decimal qty, decimal weightGrams, decimal weightCarats, decimal pureGrams)
    {
        if (qty > AvailableQty || weightGrams > AvailableWeightGrams)
            throw new InvalidOperationException("Insufficient available stock to reserve.");
        ReservedQty += qty;
        ReservedWeightGrams += weightGrams;
        ReservedWeightCarats += weightCarats;
        ReservedPureGrams += pureGrams;
        LastUpdatedAt = DateTimeOffset.UtcNow;
    }

    public void ReleaseReservation(decimal qty, decimal weightGrams, decimal weightCarats, decimal pureGrams)
    {
        ReservedQty = Math.Max(0, ReservedQty - qty);
        ReservedWeightGrams = Math.Max(0, ReservedWeightGrams - weightGrams);
        ReservedWeightCarats = Math.Max(0, ReservedWeightCarats - weightCarats);
        ReservedPureGrams = Math.Max(0, ReservedPureGrams - pureGrams);
        LastUpdatedAt = DateTimeOffset.UtcNow;
    }

    public void DecrementOnIssue(decimal qty, decimal weightGrams, decimal weightCarats, decimal pureGrams)
    {
        CurrentQty = Math.Max(0, CurrentQty - qty);
        CurrentWeightGrams = Math.Max(0, CurrentWeightGrams - weightGrams);
        CurrentWeightCarats = Math.Max(0, CurrentWeightCarats - weightCarats);
        CurrentPureGrams = Math.Max(0, CurrentPureGrams - pureGrams);
        // Also release the corresponding reservation
        ReservedQty = Math.Max(0, ReservedQty - qty);
        ReservedWeightGrams = Math.Max(0, ReservedWeightGrams - weightGrams);
        ReservedWeightCarats = Math.Max(0, ReservedWeightCarats - weightCarats);
        ReservedPureGrams = Math.Max(0, ReservedPureGrams - pureGrams);
        LastUpdatedAt = DateTimeOffset.UtcNow;
    }

    // Legacy method kept for compatibility
    public void UpdateBalance(decimal qty, decimal weightGrams, decimal avgCost)
    {
        CurrentQty = qty;
        CurrentWeightGrams = weightGrams;
        AverageCost = avgCost;
        LastUpdatedAt = DateTimeOffset.UtcNow;
    }
}
