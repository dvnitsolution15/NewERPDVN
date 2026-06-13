using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.PlatingRates;

[Authorize]
public class PlatingRatesModel(EosDbContext db) : PageModel
{
    public List<MasterPlatingRate> Rates { get; private set; } = new();
    public List<MasterMetal> Metals { get; private set; } = new();
    public List<MasterCategory> Categories { get; private set; } = new();

    public async Task OnGetAsync() {
        Rates = await db.MasterPlatingRates.Where(r=>r.IsActive).OrderBy(r=>r.MetalId).ToListAsync();
        Metals = await db.MasterMetals.Where(m=>m.IsActive).ToListAsync();
        Categories = await db.MasterCategories.Where(c=>c.IsActive).ToListAsync();
    }

    public async Task<IActionResult> OnPostAsync(int MetalId, int CategoryId, decimal PricePerGram, decimal PricePerPiece, int DomainId) {
        db.MasterPlatingRates.Add(new MasterPlatingRate { MetalId=MetalId, CategoryId=CategoryId, WidthFromMM=0, WidthToMM=999, OverlayPatternId=2, SubPatternId=3, DomainId=DomainId, PricePerGramINR=PricePerGram, PricePerPieceINR=PricePerPiece, IsActive=true, EffectiveDate=DateOnly.FromDateTime(DateTime.Today) });
        await db.SaveChangesAsync();
        TempData["Success"] = "Plating rate added.";
        return RedirectToPage();
    }

    public string MetalName(int id) => Metals.FirstOrDefault(m=>m.MetalId==id)?.MetalName ?? id.ToString();
    public string CatName(int id) => Categories.FirstOrDefault(c=>c.CategoryId==id)?.CategoryName ?? id.ToString();
}