using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.Domains;

public class IndexModel(EosDbContext db) : PageModel
{
    public List<MasterWebsiteDomain> Domains { get; set; } = new();

    public async Task OnGetAsync()
    {
        Domains = await db.MasterWebsiteDomains.OrderBy(d => d.DomainId).ToListAsync();
    }

    public async Task<IActionResult> OnPostAddDomainAsync(string domainName, string? domainUrl, string buyingUnit)
    {
        if (string.IsNullOrWhiteSpace(domainName)) { TempData["Error"] = "Domain name required."; return RedirectToPage(); }
        db.MasterWebsiteDomains.Add(new MasterWebsiteDomain { DomainName = domainName.Trim(), DomainUrl = domainUrl?.Trim(), BuyingUnit = string.IsNullOrWhiteSpace(buyingUnit) ? "Pcs" : buyingUnit, IsActive = true, CreatedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();
        TempData["Success"] = $"Domain '{domainName}' added.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditDomainAsync(int id, string domainName, string? domainUrl, string buyingUnit)
    {
        var e = await db.MasterWebsiteDomains.FindAsync(id);
        if (e == null) { TempData["Error"] = "Domain not found."; return RedirectToPage(); }
        e.DomainName = domainName.Trim();
        e.DomainUrl = domainUrl?.Trim();
        e.BuyingUnit = string.IsNullOrWhiteSpace(buyingUnit) ? "Pcs" : buyingUnit;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Domain '{domainName}' updated.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleDomainAsync(int id)
    {
        var e = await db.MasterWebsiteDomains.FindAsync(id);
        if (e == null) { TempData["Error"] = "Domain not found."; return RedirectToPage(); }
        e.IsActive = !e.IsActive;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Domain '{e.DomainName}' {(e.IsActive ? "activated" : "deactivated")}.";
        return RedirectToPage();
    }
}
