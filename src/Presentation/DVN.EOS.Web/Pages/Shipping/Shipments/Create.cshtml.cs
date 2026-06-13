using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Shipping.Domain;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Shipping.Shipments;

[Authorize]
public class CreateModel(EosDbContext db, ICurrentUserService currentUser, ISequenceGenerator sequences) : PageModel
{
    [BindProperty] public string CustomerCode { get; set; } = "";
    [BindProperty] public string? SalesOrderNumber { get; set; }
    [BindProperty] public string? CarrierCode { get; set; }
    [BindProperty] public string? ServiceType { get; set; }
    [BindProperty] public decimal TotalWeightKg { get; set; } = 0.5m;
    [BindProperty] public decimal DeclaredValue { get; set; } = 0;
    [BindProperty] public string DeclaredCurrency { get; set; } = "USD";

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(CustomerCode) || DeclaredValue <= 0)
        {
            TempData["Error"] = "Customer Code and Declared Value are required.";
            return Page();
        }

        var customer = await db.Customers.FirstOrDefaultAsync(c =>
            c.TenantId == currentUser.TenantId &&
            c.CustomerCode == CustomerCode.Trim().ToUpperInvariant() &&
            !c.IsDeleted);

        if (customer is null)
        {
            TempData["Error"] = $"Customer '{CustomerCode}' not found.";
            return Page();
        }

        var number = await sequences.NextAsync(currentUser.TenantId, "SHP");
        var shipment = Shipment.Create(currentUser.TenantId, number, customer.Id,
            DeclaredValue, DeclaredCurrency, currentUser.UserId);

        db.Shipments.Add(shipment);
        await db.SaveChangesAsync();

        TempData["Success"] = $"Shipment {number} created. Generate documents and book with carrier next.";
        return RedirectToPage("/Shipping/Shipments");
    }
}
