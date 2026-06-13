using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Inventory;

[Authorize]
public class LotsModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<LotRow> Lots { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var tenantId = currentUser.TenantId;

        var lots = await db.InventoryLots
            .Where(l => l.TenantId == tenantId)
            .OrderByDescending(l => l.ReceiptDate)
            .Take(500)
            .ToListAsync();

        var itemIds = lots.Select(l => l.ItemId).Distinct().ToList();
        var items = await db.InventoryItems
            .Where(i => itemIds.Contains(i.Id))
            .Select(i => new { i.Id, i.ItemCode, i.ItemName })
            .ToListAsync();
        var itemMap = items.ToDictionary(i => i.Id);

        Lots = lots.Select(l =>
        {
            itemMap.TryGetValue(l.ItemId, out var item);
            return new LotRow(
                l.LotNumber,
                item?.ItemCode ?? l.ItemId.ToString()[..8],
                item?.ItemName ?? "",
                l.ReceiptDate,
                l.QtyReceived, l.WeightGramsReceived,
                l.RemainingQty, l.RemainingWeightGrams,
                l.UnitCost, l.CostCurrency,
                l.VendorId,
                l.Status.ToString());
        }).ToList();
    }

    public record LotRow(
        string LotNumber, string ItemCode, string ItemDesc,
        DateTimeOffset ReceiptDate,
        decimal ReceivedQty, decimal ReceivedWeightGrams,
        decimal RemainingQty, decimal RemainingWeightGrams,
        decimal UnitCost, string CostCurrency,
        Guid? VendorId, string Status);
}
