using DVN.EOS.Inventory.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Inventory;

[Authorize]
public class ShortfallsModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<ShortfallRow> Shortfalls { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var tenantId = currentUser.TenantId;

        // Load all active inventory items and their available balances
        var balances = await db.StockBalances
            .Where(b => b.TenantId == tenantId)
            .ToListAsync();
        var balanceMap = balances.ToDictionary(b => b.ItemId);

        var items = await db.InventoryItems
            .Where(i => i.TenantId == tenantId && i.IsActive)
            .ToListAsync();
        var itemMap = items.ToDictionary(i => i.Id);

        var tenantGuid = tenantId.Value;

        // Get all orders with confirmed status that are pending inventory allocation
        var orders = await db.DvnOrders
            .Include(o => o.Lines)
            .Where(o => o.TenantId == tenantGuid && o.Status == "Confirmed")
            .ToListAsync();

        var rows = new List<ShortfallRow>();
        foreach (var order in orders)
        {
            foreach (var line in order.Lines)
            {
                if (line.DesignId is null) continue;

                var item = items.FirstOrDefault(i =>
                    i.DesignId == line.DesignId &&
                    i.ItemType == InventoryItemType.ReadyPiece);
                if (item is null) continue;

                balanceMap.TryGetValue(item.Id, out var bal);
                var available = (int)(bal?.AvailableQty ?? 0);
                var required = line.TotalPcs;
                var shortfall = required - available;
                if (shortfall <= 0) continue;

                rows.Add(new ShortfallRow(
                    order.DvnOrderId,
                    item.Id,
                    item.ItemCode,
                    item.ItemName,
                    required, available, shortfall,
                    $"{required} pcs",
                    $"{available} pcs",
                    $"{shortfall} pcs"));
            }
        }
        Shortfalls = rows;
    }

    public record ShortfallRow(
        int SalesOrderId,
        Guid ItemId,
        string ItemCode, string Description,
        int Required, int Available, int Shortfall,
        string RequiredDisplay, string AvailableDisplay, string ShortfallDisplay);
}
