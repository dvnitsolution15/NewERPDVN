using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.LabourRates;

[Authorize]
public class LabourRatesModel(EosDbContext db) : PageModel
{
    public List<MasterLabourRate> Rates { get; private set; } = new();
    public List<MasterCategory> Categories { get; private set; } = new();
    public List<MasterMetal> Metals { get; private set; } = new();
    public List<MasterMetalKarat> Karats { get; private set; } = new();

    public async Task OnGetAsync() {
        Rates = await db.MasterLabourRates.Where(r=>r.IsActive).OrderBy(r=>r.CategoryId).ThenBy(r=>r.MetalId).ThenBy(r=>r.GradeId).ToListAsync();
        Categories = await db.MasterCategories.Where(c=>c.IsActive).OrderBy(c=>c.DisplayOrder).ToListAsync();
        Metals = await db.MasterMetals.Where(m=>m.IsActive).ToListAsync();
        Karats = await db.MasterMetalKarats.Where(k=>k.IsActive).ToListAsync();
    }

    public async Task<IActionResult> OnPostAsync(int CategoryId, int MetalId, int KaratId, int GradeId, string LabourBasis, decimal PerGramRate, decimal PerPieceRate, int DomainId) {
        db.MasterLabourRates.Add(new MasterLabourRate { CategoryId=CategoryId, MetalId=MetalId, KaratId=KaratId, ProcessId=13, CombinationId=19, DomainId=DomainId, GradeId=GradeId, LabourBasis=LabourBasis, PerGramRate=PerGramRate, PerPieceRate=PerPieceRate, EffectiveDate=DateOnly.FromDateTime(DateTime.Today), IsActive=true, CreatedAt=DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();
        TempData["Success"] = "Labour rate added.";
        return RedirectToPage();
    }

    public string CatName(int id) => Categories.FirstOrDefault(c=>c.CategoryId==id)?.CategoryName ?? id.ToString();
    public string MetalName(int id) => Metals.FirstOrDefault(m=>m.MetalId==id)?.MetalName ?? id.ToString();
    public string KaratName(int id) => Karats.FirstOrDefault(k=>k.KaratId==id)?.KaratName ?? id.ToString();
}