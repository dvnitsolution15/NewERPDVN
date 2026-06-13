using DVN.EOS.Inventory.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Inventory;

[Authorize]
public class ReservationsModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<ReservationRow> Rows { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var tenantId = currentUser.TenantId;

        var reservations = await db.InventoryReservations
            .Where(r => r.TenantId == tenantId &&
                        (r.Status == ReservationStatus.Reserved || r.Status == ReservationStatus.Issued))
            .OrderByDescending(r => r.ReservedAt)
            .Take(500)
            .ToListAsync();

        var itemIds = reservations.Select(r => r.ItemId).Distinct().ToList();
        var items = await db.InventoryItems
            .Where(i => itemIds.Contains(i.Id))
            .Select(i => new { i.Id, i.ItemCode, i.ItemName })
            .ToListAsync();
        var itemMap = items.ToDictionary(i => i.Id);

        Rows = reservations.Select(r =>
        {
            itemMap.TryGetValue(r.ItemId, out var item);
            return new ReservationRow(
                item?.ItemCode ?? r.ItemId.ToString()[..8],
                item?.ItemName ?? "",
                r.SalesOrderId, r.SalesOrderLineId,
                r.ReservedQty, r.ReservedWeightGrams, r.ReservedWeightCarats,
                r.Status.ToString(),
                r.ReservedAt);
        }).ToList();
    }

    public record ReservationRow(
        string ItemCode, string ItemDesc,
        int SalesOrderId, int OrderLineId,
        decimal ReservedQty, decimal ReservedGrams, decimal ReservedCarats,
        string Status, DateTimeOffset CreatedAt);
}
