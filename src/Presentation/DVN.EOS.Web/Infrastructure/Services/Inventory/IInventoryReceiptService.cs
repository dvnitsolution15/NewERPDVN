using DVN.EOS.Inventory.Domain;
using DVN.EOS.MetalAccounting.Application;
using DVN.EOS.MetalAccounting.Domain;
using DVN.EOS.Procurement.Domain;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.SharedKernel.ValueObjects;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Services.Inventory;

public record GRNPostResult(bool Success, string? Error, List<long> CreatedLotIds);

public interface IInventoryReceiptService
{
    /// <summary>
    /// Posts a GRN in a single atomic transaction:
    /// 1. Validates inspection result and ceiling check
    /// 2. Creates InventoryLot per GRN line
    /// 3. Increments StockBalance (weighted-avg cost)
    /// 4. Writes Metal/Stone Ledger Receipt rows
    /// 5. Flips GRN status to Posted
    /// </summary>
    Task<GRNPostResult> PostGRNAsync(Guid grnId, TenantId tenantId, UserId postedBy,
        CancellationToken ct = default);
}

public class InventoryReceiptService(
    EosDbContext db,
    ICostCeilingService ceilingService,
    IStoneLedgerService stoneLedger,
    IMetalLedgerRepository metalLedger) : IInventoryReceiptService
{
    public async Task<GRNPostResult> PostGRNAsync(Guid grnId, TenantId tenantId,
        UserId postedBy, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var grn = await db.GoodsReceiptNotes
                .Include(g => g.Lines)
                .FirstOrDefaultAsync(g => g.Id == grnId && g.TenantId == tenantId, ct);

            if (grn is null) return new GRNPostResult(false, "GRN not found.", []);
            if (grn.Status != GRNStatus.Draft) return new GRNPostResult(false, $"GRN is already {grn.Status}.", []);

            var lotIds = new List<long>();

            foreach (var line in grn.Lines)
            {
                // Load inventory item to determine type
                var item = await db.InventoryItems.FindAsync([line.ItemId], ct);
                if (item is null) return new GRNPostResult(false, $"Item {line.ItemId} not found.", []);

                // Cost ceiling check (non-blocking if no annexure, blocking if breached without override)
                if (line.AnnexureCeiling.HasValue && line.CeilingBreached && line.OverrideApprovedBy is null)
                    return new GRNPostResult(false,
                        $"Cost ceiling breached on line {line.Id}. Finance Director override required.", []);

                // 1 — Create lot
                var lot = InventoryLot.Create(
                    tenantId, item.Id,
                    $"LOT-{grn.GRNNumber}-{line.Id:N8}",
                    line.ReceivedQty, line.ReceivedWeightGrams, line.ReceivedWeightCarats,
                    line.ActualUnitCost, line.CostCurrency,
                    Enum.TryParse<InventoryCostUnit>(line.CostUnit, out var cu) ? cu : InventoryCostUnit.PerPiece,
                    grn.VendorId, grn.Id, null,
                    postedBy);
                db.InventoryLots.Add(lot);
                await db.SaveChangesAsync(ct); // flush to get auto-generated Id
                line.SetLotId(lot.Id);
                lotIds.Add(lot.Id);

                // 2 — Increment StockBalance
                var balance = await db.StockBalances
                    .FirstOrDefaultAsync(b => b.TenantId == tenantId && b.ItemId == item.Id, ct);
                if (balance is null)
                {
                    balance = StockBalance.Create(tenantId, item.Id, Guid.Empty);
                    db.StockBalances.Add(balance);
                }
                balance.IncrementOnReceipt(
                    line.ReceivedQty, line.ReceivedWeightGrams, line.ReceivedWeightCarats,
                    pureGrams: item.FinenessPpM.HasValue
                        ? Math.Round(line.ReceivedWeightGrams * item.FinenessPpM.Value / 1000m, 4)
                        : 0m,
                    lotUnitCost: line.ActualUnitCost);

                // 3 — Write ledger entries
                if (item.ItemType == InventoryItemType.RawMetal && item.FinenessPpM.HasValue)
                {
                    var metalType = item.MetalType is not null && Enum.TryParse<MetalType>(item.MetalType, out var mt)
                        ? mt : MetalType.Gold;
                    var karat = item.FinenessPpM.Value;
                    var identity = new MetalIdentity(metalType, karat);
                    var purityFactor = karat / 1000m;
                    var pureGrams = Math.Round(line.ReceivedWeightGrams * purityFactor, 4);

                    var ledger = await metalLedger.GetOrCreateAsync(identity, tenantId, postedBy, ct);
                    ledger.PostReceipt(line.ReceivedWeightGrams, purityFactor, pureGrams,
                        "GRN", grn.Id, null, postedBy, $"GRN {grn.GRNNumber}", lot.Id);
                    await metalLedger.SaveAsync(ledger, ct);
                }
                else if (item.ItemType == InventoryItemType.RawStone && item.StoneId.HasValue)
                {
                    var stoneEntry = StoneLedgerEntry.Create(
                        tenantId,
                        item.StoneId.Value, item.ShapeId ?? 0, item.SizeId ?? 0,
                        item.ColorId ?? 0, item.ClarityId ?? 0,
                        StoneMovementType.Receipt,
                        (int)line.ReceivedQty, line.ReceivedWeightCarats,
                        "GRN", grn.Id.ToString(),
                        postedBy, lot.Id, $"GRN {grn.GRNNumber}");
                    await stoneLedger.PostAsync(stoneEntry, ct);
                }
            }

            grn.Post(postedBy);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new GRNPostResult(true, null, lotIds);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(ct);
            return new GRNPostResult(false, ex.Message, []);
        }
    }
}
