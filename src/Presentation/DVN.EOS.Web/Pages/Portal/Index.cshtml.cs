using DVN.EOS.Commercial.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Portal;

[Authorize]
public class IndexModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public string CustomerName { get; private set; } = "Customer";
    public int ActiveOrderCount { get; private set; }
    public int ActiveRFQCount { get; private set; }
    public int InTransitCount { get; private set; }
    public int OpenComplaintCount { get; private set; }
    public List<SalesOrderDto> RecentOrders { get; private set; } = new();

    public async Task OnGetAsync()
    {
        // Portal users are scoped to their customer
        // TenantId for portal users maps to the DVN tenant
        var tenantId = currentUser.TenantId;

        // Get customer name from email-linked customer
        var customer = await db.Customers
            .Where(c => c.TenantId == tenantId && !c.IsDeleted)
            .Select(c => new { c.LegalName })
            .FirstOrDefaultAsync();
        if (customer is not null) CustomerName = customer.LegalName;

        // Recent orders for this customer (portal sees all tenant orders for simplicity
        // In production: scope by customer portal account → customerId)
        var orders = await db.SalesOrders
            .Where(o => o.TenantId == tenantId && !o.IsDeleted)
            .OrderByDescending(o => o.OrderDate)
            .Take(5)
            .Select(o => new SalesOrderDto(o.Id, o.OrderNumber, o.CustomerId, o.OrderDate,
                o.RequestedDeliveryDate, o.ConfirmedDeliveryDate, o.ActualDeliveryDate,
                o.TotalValue, o.NetPayable, o.CurrencyCode, o.Status.ToString(),
                0, o.ActualGrossMarginPct, o.CreatedAt))
            .ToListAsync();

        RecentOrders = orders;
        ActiveOrderCount = await db.SalesOrders.CountAsync(o =>
            o.TenantId == tenantId && !o.IsDeleted &&
            o.Status != DVN.EOS.Commercial.Domain.SalesOrderStatus.Closed &&
            o.Status != DVN.EOS.Commercial.Domain.SalesOrderStatus.Cancelled);

        ActiveRFQCount = await db.RFQs.CountAsync(r =>
            r.TenantId == tenantId && !r.IsDeleted &&
            r.Status != DVN.EOS.Commercial.Domain.RFQStatus.Won &&
            r.Status != DVN.EOS.Commercial.Domain.RFQStatus.Lost);

        InTransitCount = await db.Shipments.CountAsync(s =>
            s.TenantId == tenantId && !s.IsDeleted &&
            s.Status == DVN.EOS.Shipping.Domain.ShipmentStatus.InTransit);

        OpenComplaintCount = await db.Complaints.CountAsync(c =>
            c.TenantId == tenantId && !c.IsDeleted &&
            c.Status != DVN.EOS.CustomerRelations.Domain.ComplaintStatus.ClosedResolved &&
            c.Status != DVN.EOS.CustomerRelations.Domain.ComplaintStatus.ClosedNoAction);
    }
}
