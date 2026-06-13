using DVN.EOS.Inventory.Domain;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Sales;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Services.Inventory;

public enum AvailabilityStatus { Sufficient, Partial, Insufficient }

public record LineAvailability(
    int OrderLineId,
    string Description,
    AvailabilityStatus Status,
    // Metal
    decimal RequiredPureGrams,
    decimal AvailablePureGrams,
    decimal ShortfallPureGrams,
    // Stone
    decimal RequiredCarats,
    decimal AvailableCarats,
    decimal ShortfallCarats,
    // Piece
    int RequiredPieces,
    int AvailablePieces,
    int ShortfallPieces);

public record AvailabilityResult(
    bool AllSufficient,
    List<LineAvailability> Lines,
    List<Guid> CreatedReservationIds);

public interface IInventoryAvailabilityService
{
    /// <summary>
    /// For each order line, checks available stock vs required.
    /// If sufficient, atomically creates InventoryReservation rows.
    /// If any line is short, returns the shortfall and does NOT reserve (order stays PendingInventory).
    /// </summary>
    Task<AvailabilityResult> CheckAndAllocateAsync(int salesOrderId, TenantId tenantId,
        UserId reservedBy, CancellationToken ct = default);

    Task ReleaseAllocationsAsync(int salesOrderId, TenantId tenantId,
        UserId releasedBy, CancellationToken ct = default);
}

public class InventoryAvailabilityService(EosDbContext db) : IInventoryAvailabilityService
{
    public async Task<AvailabilityResult> CheckAndAllocateAsync(int salesOrderId, TenantId tenantId,
        UserId reservedBy, CancellationToken ct = default)
    {
        var tenantGuid = tenantId.Value;
        var order = await db.DvnOrders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.DvnOrderId == salesOrderId && o.TenantId == tenantGuid, ct);

        if (order is null)
            return new AvailabilityResult(false, [], []);

        var lineResults = new List<LineAvailability>();
        var allSufficient = true;

        foreach (var line in order.Lines)
        {
            // Derive requirements from line metadata
            // NetWeightGrams on the order line = gross weight per pc × TotalPcs
            var requiredGross = line.NetWeightGrams * line.TotalPcs;

            // Find matching inventory item for this design/metal
            var item = await db.InventoryItems
                .Where(i => i.TenantId == tenantId && i.DesignId == line.DesignId &&
                            i.ItemType == InventoryItemType.ReadyPiece && i.IsActive)
                .FirstOrDefaultAsync(ct);

            decimal availPure = 0, reqPure = 0, availCarats = 0, reqCarats = 0;
            int availPieces = 0, reqPieces = line.TotalPcs;

            if (item is not null)
            {
                var balance = await db.StockBalances
                    .FirstOrDefaultAsync(b => b.TenantId == tenantId && b.ItemId == item.Id, ct);
                if (balance is not null)
                {
                    availPieces = (int)balance.AvailableQty;
                    availPure = balance.AvailablePureGrams;
                    availCarats = balance.AvailableWeightCarats;
                }
            }

            var shortPieces = Math.Max(0, reqPieces - availPieces);
            var status = shortPieces == 0 ? AvailabilityStatus.Sufficient
                       : shortPieces < reqPieces ? AvailabilityStatus.Partial
                       : AvailabilityStatus.Insufficient;

            if (status != AvailabilityStatus.Sufficient) allSufficient = false;

            lineResults.Add(new LineAvailability(
                line.OrderLineId, line.Description, status,
                reqPure, availPure, Math.Max(0, reqPure - availPure),
                reqCarats, availCarats, Math.Max(0, reqCarats - availCarats),
                reqPieces, availPieces, shortPieces));
        }

        if (!allSufficient)
            return new AvailabilityResult(false, lineResults, []);

        // All sufficient — create reservations atomically
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var reservationIds = new List<Guid>();
        try
        {
            var orderLinesList = order.Lines.ToList();
            for (var idx = 0; idx < orderLinesList.Count && idx < lineResults.Count; idx++)
            {
                var line = orderLinesList[idx];
                var la = lineResults[idx];

                var item = await db.InventoryItems
                    .Where(i => i.TenantId == tenantId && i.DesignId == line.DesignId &&
                                i.ItemType == InventoryItemType.ReadyPiece && i.IsActive)
                    .FirstOrDefaultAsync(ct);
                if (item is null) continue;

                var balance = await db.StockBalances
                    .Where(b => b.TenantId == tenantId && b.ItemId == item.Id)
                    .FirstOrDefaultAsync(ct);
                if (balance is null) continue;

                balance.Reserve(la.RequiredPieces, 0, 0, 0);

                var reservation = InventoryReservation.Create(
                    tenantId, item.Id, null,
                    salesOrderId, line.OrderLineId,
                    la.RequiredPieces, 0, 0, 0,
                    reservedBy);
                db.InventoryReservations.Add(reservation);
                reservationIds.Add(reservation.Id);
            }
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }

        return new AvailabilityResult(true, lineResults, reservationIds);
    }

    public async Task ReleaseAllocationsAsync(int salesOrderId, TenantId tenantId,
        UserId releasedBy, CancellationToken ct = default)
    {
        var reservations = await db.InventoryReservations
            .Where(r => r.TenantId == tenantId && r.SalesOrderId == salesOrderId &&
                        r.Status == ReservationStatus.Reserved)
            .ToListAsync(ct);

        foreach (var res in reservations)
        {
            var balance = await db.StockBalances
                .FirstOrDefaultAsync(b => b.TenantId == tenantId && b.ItemId == res.ItemId, ct);
            balance?.ReleaseReservation(res.ReservedQty, res.ReservedWeightGrams,
                res.ReservedWeightCarats, res.ReservedPureGrams);
            res.Release(releasedBy, "Order cancelled/released");
        }
        await db.SaveChangesAsync(ct);
    }
}
