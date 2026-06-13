using DVN.EOS.Procurement.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.Procurement.Vendors;

[Authorize]
public class CreateModel(
    EosDbContext db,
    ICurrentUserService currentUser,
    ISequenceGenerator sequences) : PageModel
{
    [BindProperty] public string LegalName { get; set; } = "";
    [BindProperty] public string? TradeName { get; set; }
    [BindProperty] public string Category { get; set; } = "Other";
    [BindProperty] public string? Country { get; set; }
    [BindProperty] public string CurrencyCode { get; set; } = "USD";
    [BindProperty] public string? PaymentTerms { get; set; }
    [BindProperty] public string? TaxId { get; set; }
    [BindProperty] public string? ContactName { get; set; }
    [BindProperty] public string? ContactEmail { get; set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(LegalName))
        {
            TempData["Error"] = "Legal Name is required.";
            return Page();
        }

        var code = await sequences.NextAsync(currentUser.TenantId, "VND");
        var vendor = Vendor.Create(currentUser.TenantId, code, LegalName.Trim(), Category, currentUser.UserId);

        db.Vendors.Add(vendor);
        await db.SaveChangesAsync();

        TempData["Success"] = $"Vendor {code} — {LegalName} registered successfully.";
        return RedirectToPage("/Procurement/Vendors");
    }
}
