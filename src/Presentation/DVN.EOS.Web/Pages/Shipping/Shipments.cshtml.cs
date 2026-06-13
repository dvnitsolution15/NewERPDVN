using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Shipping.Domain;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Shipping;

[Authorize]
public class ShipmentsModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<Shipment> Shipments { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int InTransitCount { get; private set; }

    [FromQuery] public string? Search { get; set; }
    [FromQuery] public string? Status { get; set; }
    [FromQuery] public int Page { get; set; } = 1;

    public async Task OnGetAsync()
    {
        var q = db.Shipments.Where(s => s.TenantId == currentUser.TenantId && !s.IsDeleted);
        if (!string.IsNullOrWhiteSpace(Search))
            q = q.Where(s => s.ShipmentNumber.Contains(Search) ||
                            (s.TrackingNumber != null && s.TrackingNumber.Contains(Search)));
        if (!string.IsNullOrWhiteSpace(Status) && Enum.TryParse<ShipmentStatus>(Status, out var status))
            q = q.Where(s => s.Status == status);

        TotalCount = await q.CountAsync();
        Shipments = await q.OrderByDescending(s => s.CreatedAt)
            .Skip((Page - 1) * 25).Take(25).ToListAsync();

        InTransitCount = await db.Shipments.CountAsync(s =>
            s.TenantId == currentUser.TenantId && !s.IsDeleted &&
            (s.Status == ShipmentStatus.InTransit || s.Status == ShipmentStatus.Collected ||
             s.Status == ShipmentStatus.OutForDelivery || s.Status == ShipmentStatus.CustomsHold));
    }
}
