using DVN.EOS.Inventory.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Inventory;

[Authorize]
public class ItemsModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<InventoryItem> Items { get; private set; } = new();
    public Dictionary<Guid, decimal> CurrentQuantities { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int AlertCount { get; private set; }

    [FromQuery] public string? Search { get; set; }
    [FromQuery] public string? Category { get; set; }
    [FromQuery] public int Page { get; set; } = 1;

    public async Task OnGetAsync()
    {
        var q = db.InventoryItems.Where(i => i.TenantId == currentUser.TenantId && !i.IsDeleted);
        if (!string.IsNullOrWhiteSpace(Search))
            q = q.Where(i => i.ItemName.Contains(Search) || i.ItemCode.Contains(Search));
        if (!string.IsNullOrWhiteSpace(Category))
            q = q.Where(i => i.Category == Category);

        TotalCount = await q.CountAsync();
        Items = await q.OrderBy(i => i.ItemCode).Skip((Page - 1) * 25).Take(25).ToListAsync();

        // Stock balances aggregated per item
        var itemIds = Items.Select(i => i.Id).ToList();
        CurrentQuantities = await db.StockBalances
            .Where(b => itemIds.Contains(b.ItemId) && b.TenantId == currentUser.TenantId)
            .GroupBy(b => b.ItemId)
            .Select(g => new { ItemId = g.Key, Total = g.Sum(b => b.CurrentQty) })
            .ToDictionaryAsync(x => x.ItemId, x => x.Total);

        AlertCount = Items.Count(i =>
            (CurrentQuantities.TryGetValue(i.Id, out var qty) ? qty : 0) <= i.ReorderPoint);
    }
}
