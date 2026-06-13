using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.Margins;

[Authorize]
public class MarginsModel(EosDbContext db) : PageModel
{
    public List<MasterMarginRate> Margins { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Margins = await db.MasterMarginRates
            .OrderBy(m => m.DomainId).ThenBy(m => m.GradeId)
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostAsync(int DomainId, int GradeId, decimal MarginValue, DateOnly EffectiveDate)
    {
        var existing = await db.MasterMarginRates
            .FirstOrDefaultAsync(m => m.DomainId == DomainId && m.GradeId == GradeId && m.IsActive);
        if (existing is not null)
        {
            existing.MarginValue = MarginValue;
            existing.EffectiveDate = EffectiveDate;
        }
        else
        {
            db.MasterMarginRates.Add(new MasterMarginRate
            {
                DomainId = DomainId, GradeId = GradeId,
                MarginBasis = "Percent", MarginValue = MarginValue,
                EffectiveDate = EffectiveDate, IsActive = true
            });
        }
        await db.SaveChangesAsync();
        TempData["Success"] = "Margin rule saved.";
        return RedirectToPage();
    }
}
