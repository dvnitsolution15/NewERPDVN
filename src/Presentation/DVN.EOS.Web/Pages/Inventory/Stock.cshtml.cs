using DVN.EOS.Inventory.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Inventory;

[Authorize]
public class StockModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public int TotalSkus { get; private set; }
    public int ZeroStockSkus { get; private set; }
    public decimal TotalPureGrams { get; private set; }
    public decimal TotalCarats { get; private set; }
    public List<StockRow> Rows { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var tenantId = currentUser.TenantId;

        var items = await db.InventoryItems
            .Where(i => i.TenantId == tenantId && i.IsActive)
            .ToListAsync();

        var balances = await db.StockBalances
            .Where(b => b.TenantId == tenantId)
            .ToListAsync();

        var balanceMap = balances.ToDictionary(b => b.ItemId);

        Rows = items.Select(item =>
        {
            balanceMap.TryGetValue(item.Id, out var bal);
            var avgCost = bal?.AverageCost ?? 0;
            var qty = bal?.CurrentQty ?? 0;
            var wg = bal?.CurrentWeightGrams ?? 0;
            var wc = bal?.CurrentWeightCarats ?? 0;
            var pg = bal?.CurrentPureGrams ?? 0;

            return new StockRow(
                item.ItemCode,
                item.ItemName,
                item.ItemType.ToString(),
                item.BaseUnit.ToString(),
                qty, wg, wc, pg,
                bal?.ReservedQty ?? 0,
                bal?.ReservedWeightGrams ?? 0,
                bal?.ReservedWeightCarats ?? 0,
                bal?.AvailableQty ?? qty,
                bal?.AvailableWeightGrams ?? wg,
                bal?.AvailableWeightCarats ?? wc,
                bal?.AvailablePureGrams ?? pg,
                avgCost,
                avgCost * (item.BaseUnit == InventoryBaseUnit.Gram ? wg
                         : item.BaseUnit == InventoryBaseUnit.Carat ? wc
                         : qty));
        }).OrderBy(r => r.ItemType).ThenBy(r => r.ItemCode).ToList();

        TotalSkus = Rows.Count;
        ZeroStockSkus = Rows.Count(r => r.CurrentQty <= 0 && r.CurrentWeightGrams <= 0);
        TotalPureGrams = Rows.Sum(r => r.AvailablePureGrams);
        TotalCarats = Rows.Sum(r => r.AvailableWeightCarats);
    }

    public record StockRow(
        string ItemCode, string Description, string ItemType, string BaseUnit,
        decimal CurrentQty, decimal CurrentWeightGrams, decimal CurrentWeightCarats, decimal CurrentPureGrams,
        decimal ReservedQty, decimal ReservedWeightGrams, decimal ReservedWeightCarats,
        decimal AvailableQty, decimal AvailableWeightGrams, decimal AvailableWeightCarats, decimal AvailablePureGrams,
        decimal AverageCost, decimal TotalValue);
}
