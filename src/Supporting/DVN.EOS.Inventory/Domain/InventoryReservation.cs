using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Inventory.Domain;

public enum ReservationStatus { Reserved, Issued, Released, Cancelled }

/// <summary>
/// Links reserved stock to a Sales Order line. One row per item per order line.
/// Status flips to Issued when production consumes the stock.
/// RowVersion prevents concurrent double-allocation.
/// </summary>
public class InventoryReservation : Entity<Guid>
{
    public TenantId TenantId { get; private set; } = default!;
    public Guid ItemId { get; private set; }
    public long? LotId { get; private set; }

    // Order linkage (using sales.Orders int PKs)
    public int SalesOrderId { get; private set; }
    public int SalesOrderLineId { get; private set; }
    public Guid? ProductionOrderId { get; private set; }

    // Reserved amounts
    public decimal ReservedQty { get; private set; }
    public decimal ReservedWeightGrams { get; private set; }
    public decimal ReservedWeightCarats { get; private set; }
    public decimal ReservedPureGrams { get; private set; }

    public ReservationStatus Status { get; private set; }
    public string? Notes { get; private set; }

    public UserId ReservedBy { get; private set; } = default!;
    public DateTimeOffset ReservedAt { get; private set; }
    public UserId? IssuedBy { get; private set; }
    public DateTimeOffset? IssuedAt { get; private set; }
    public UserId? ReleasedBy { get; private set; }
    public DateTimeOffset? ReleasedAt { get; private set; }

    // Concurrency token
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private InventoryReservation() { }

    public static InventoryReservation Create(
        TenantId tenantId, Guid itemId, long? lotId,
        int salesOrderId, int salesOrderLineId,
        decimal qty, decimal weightGrams, decimal weightCarats, decimal pureGrams,
        UserId reservedBy, string? notes = null)
    {
        return new InventoryReservation
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ItemId = itemId,
            LotId = lotId,
            SalesOrderId = salesOrderId,
            SalesOrderLineId = salesOrderLineId,
            ReservedQty = qty,
            ReservedWeightGrams = weightGrams,
            ReservedWeightCarats = weightCarats,
            ReservedPureGrams = pureGrams,
            Status = ReservationStatus.Reserved,
            Notes = notes,
            ReservedBy = reservedBy,
            ReservedAt = DateTimeOffset.UtcNow
        };
    }

    public void MarkIssued(Guid productionOrderId, UserId issuedBy)
    {
        if (Status != ReservationStatus.Reserved)
            throw new InvalidOperationException($"Cannot issue a reservation in state {Status}.");
        ProductionOrderId = productionOrderId;
        Status = ReservationStatus.Issued;
        IssuedBy = issuedBy;
        IssuedAt = DateTimeOffset.UtcNow;
    }

    public void Release(UserId releasedBy, string? reason = null)
    {
        if (Status == ReservationStatus.Issued)
            throw new InvalidOperationException("Cannot release already-issued stock. Create a Return instead.");
        Status = ReservationStatus.Released;
        ReleasedBy = releasedBy;
        ReleasedAt = DateTimeOffset.UtcNow;
        Notes = reason ?? Notes;
    }
}
