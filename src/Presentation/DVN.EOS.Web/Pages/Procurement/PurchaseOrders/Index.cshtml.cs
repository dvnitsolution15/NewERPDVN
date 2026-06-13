using DVN.EOS.Procurement.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Procurement.PurchaseOrders;

[Authorize]
public class IndexModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<PORow> POs { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var tenantId = currentUser.TenantId;

        try
        {
            var pos = await db.PurchaseOrders
                .Include(p => p.Lines)
                .Where(p => p.TenantId == tenantId)
                .OrderByDescending(p => p.CreatedAt)
                .Take(200)
                .ToListAsync();

            POs = pos.Select(p => new PORow(
                p.Id,
                p.PONumber,
                p.VendorId,
                p.Lines.Count,
                p.TotalValue,
                p.Currency,
                p.CostCeilingCheckPassed,
                p.Status.ToString(),
                p.ExpectedDeliveryDate,
                p.CreatedAt)).ToList();
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"DB error: {ex.GetType().Name} — {ex.Message}";
        }
    }

    public record PORow(
        Guid Id, string PONumber,
        Guid VendorId, int LineCount,
        decimal TotalCost, string Currency,
        bool CostCeilingCheckPassed,
        string Status,
        DateOnly? ExpectedDelivery,
        DateTimeOffset CreatedAt);
}
