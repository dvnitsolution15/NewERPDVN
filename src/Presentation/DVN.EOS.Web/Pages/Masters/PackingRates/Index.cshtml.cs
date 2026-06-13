using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.PackingRates;

[Authorize]
public class PackingRatesModel(EosDbContext db) : PageModel
{
    public List<MasterPackingRate> Rates { get; private set; } = new();
    public List<MasterCategory> Categories { get; private set; } = new();

    public async Task OnGetAsync() {
        Rates = await db.MasterPackingRates.Where(r=>r.IsActive).OrderBy(r=>r.CategoryId).ToListAsync();
        Categories = await db.MasterCategories.Where(c=>c.IsActive).ToListAsync();
    }

    public async Task<IActionResult> OnPostAsync(int CategoryId, decimal PricePerPiece, int DomainId) {
        db.MasterPackingRates.Add(new MasterPackingRate { CategoryId=CategoryId, DomainId=DomainId, PricePerPieceINR=PricePerPiece, IsActive=true, EffectiveDate=DateOnly.FromDateTime(DateTime.Today) });
        await db.SaveChangesAsync();
        TempData["Success"] = "Packing rate added.";
        return RedirectToPage();
    }

    public string CatName(int id) => id==0?"All":Categories.FirstOrDefault(c=>c.CategoryId==id)?.CategoryName ?? id.ToString();
}