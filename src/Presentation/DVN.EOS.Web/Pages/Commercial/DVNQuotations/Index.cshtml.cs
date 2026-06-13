using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace DVN.EOS.Web.Pages.Commercial.DVNQuotations;
[Authorize]
public class DVNQuotationsModel(EosDbContext db) : PageModel
{
    public List<SalesQuotation> Quotations { get; private set; } = new();
    public async Task OnGetAsync()
    {
        Quotations = await db.SalesQuotations.Include(q => q.Lines).OrderByDescending(q => q.CreatedAt).Take(50).ToListAsync();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var qt = await db.SalesQuotations.FindAsync(id);
        if (qt is null) { TempData["Error"] = "Quotation not found."; return RedirectToPage(); }

        var hasPI = await db.PIQuotations.AnyAsync(p => p.QuotationId == id);
        if (hasPI) { TempData["Error"] = "Cannot delete — a Proforma Invoice has been raised from this quotation."; return RedirectToPage(); }

        var no = qt.QuotationNo;
        db.SalesQuotations.Remove(qt);
        await db.SaveChangesAsync();
        TempData["Success"] = $"Quotation {no} deleted.";
        return RedirectToPage();
    }
}