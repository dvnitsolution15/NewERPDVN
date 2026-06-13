using DVN.EOS.CustomerRelations.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.Commercial.Customers;

[Authorize]
public class CreateModel(
    EosDbContext db,
    ICurrentUserService currentUser,
    ISequenceGenerator sequences) : PageModel
{
    [BindProperty] public string LegalName { get; set; } = "";
    [BindProperty] public string? TradeName { get; set; }
    [BindProperty] public string? CustomerType { get; set; }
    [BindProperty] public string Tier { get; set; } = "Bronze";
    [BindProperty] public string? Country { get; set; }
    [BindProperty] public string CurrencyCode { get; set; } = "USD";
    [BindProperty] public string? PaymentTerms { get; set; }
    [BindProperty] public decimal CreditLimit { get; set; } = 0;
    [BindProperty] public string? ContactName { get; set; }
    [BindProperty] public string? ContactEmail { get; set; }
    [BindProperty] public string? ContactPhone { get; set; }
    [BindProperty] public string? Notes { get; set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(LegalName))
        {
            TempData["Error"] = "Legal Name is required.";
            return Page();
        }

        if (!Enum.TryParse<CustomerTier>(Tier, out var tier))
            tier = CustomerTier.Bronze;

        var code = await sequences.NextAsync(currentUser.TenantId, "CUST");

        var customer = Customer.Create(
            currentUser.TenantId, code, LegalName.Trim(),
            CurrencyCode, tier, currentUser.UserId, currentUser.UserId);

        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        TempData["Success"] = $"Customer {code} — {LegalName} onboarded successfully.";
        return RedirectToPage("/Commercial/Customers");
    }
}
