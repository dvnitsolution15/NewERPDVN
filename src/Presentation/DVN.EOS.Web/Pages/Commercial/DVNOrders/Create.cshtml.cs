using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace DVN.EOS.Web.Pages.Commercial.DVNOrders;

[Authorize]
public class CreateOrderModel(EosDbContext db, SalesNumberService nums, IAuditService audit) : PageModel
{
    public SalesProformaInvoice? PI { get; private set; }

    public async Task<IActionResult> OnGetAsync(int? piId)
    {
        if (piId.HasValue)
        {
            PI = await db.SalesProformaInvoices.Include(p => p.Lines).FirstOrDefaultAsync(p => p.PIId == piId.Value);
            var existing = await db.DvnOrders.Where(o => o.PIId == piId.Value).Select(o => new { o.DvnOrderId, o.OrderNo }).FirstOrDefaultAsync();
            if (existing is not null)
            {
                TempData["Error"] = $"Proforma Invoice already has order {existing.OrderNo}. Only one order can be created per PI.";
                return RedirectToPage("Detail", new { id = existing.DvnOrderId });
            }
        }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(
        int PIId, string CustomerName, DateOnly OrderDate,
        string? RequiredDeliveryDate, string? ConfirmedDeliveryDate,
        decimal ExchangeRateINR, decimal AdvancePaidUSD, decimal TotalValueUSD,
        string? SpecialInstructions)
    {
        var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? Guid.Empty.ToString());
        var tenantId = Guid.Parse(User.FindFirst("tenant_id")?.Value ?? Guid.Empty.ToString());
        if (await db.DvnOrders.AnyAsync(o => o.PIId == PIId))
        {
            TempData["Error"] = "This Proforma Invoice already has an order. Only one order can be created per PI.";
            return RedirectToPage("Index");
        }

        var pi = await db.SalesProformaInvoices.Include(p => p.Lines).FirstOrDefaultAsync(p => p.PIId == PIId);

        var order = new DvnOrder
        {
            OrderNo = await nums.NextOrderNoAsync(),
            TenantId = tenantId,
            PIId = PIId,
            CustomerId = pi?.CustomerId,
            CustomerName = CustomerName,
            DomainId = pi?.DomainId ?? 1,
            OrderDate = OrderDate,
            RequiredDeliveryDate = string.IsNullOrEmpty(RequiredDeliveryDate) ? null : DateOnly.Parse(RequiredDeliveryDate),
            ConfirmedDeliveryDate = string.IsNullOrEmpty(ConfirmedDeliveryDate) ? null : DateOnly.Parse(ConfirmedDeliveryDate),
            Currency = "USD",
            ExchangeRateINR = ExchangeRateINR,
            TotalValueUSD = TotalValueUSD,
            AdvancePaidUSD = AdvancePaidUSD,
            BalanceDueUSD = TotalValueUSD - AdvancePaidUSD,
            Status = "Confirmed",
            SpecialInstructions = SpecialInstructions,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };

        if (pi is not null)
        {
            foreach (var l in pi.Lines.OrderBy(x => x.Sequence))
            {
                order.Lines.Add(new DvnOrderLine
                {
                    DesignSKU = l.DesignSKU,
                    DesignId = l.DesignId,
                    Description = l.Description,
                    MetalSpec = l.MetalSpec,
                    StoneSpec = l.StoneSpec,
                    Size = l.Size,
                    Quantity = l.Quantity,
                    Unit = l.Unit,
                    TotalPcs = l.TotalPcs,
                    NetWeightGrams = l.NetWeightGrams,
                    PackingWeightGrams = l.PackingWeightGrams,
                    UnitPriceUSD = l.UnitPriceUSD,
                    TotalPriceUSD = l.TotalPriceUSD,
                    ProductionStatus = "Pending",
                    Sequence = l.Sequence
                });
            }
            pi.Status = "Accepted";
        }

        db.DvnOrders.Add(order);
        await db.SaveChangesAsync();
        await audit.LogAsync(new AuditEntry(
            new TenantId(tenantId), "DvnOrder", order.DvnOrderId.ToString(), "Created",
            new UserId(userId), HttpContext.Connection.RemoteIpAddress?.ToString(),
            null, new { order.OrderNo, order.CustomerName, order.TotalValueUSD }));
        TempData["Success"] = $"Order {order.OrderNo} confirmed!";
        return RedirectToPage("Detail", new { id = order.DvnOrderId });
    }
}
