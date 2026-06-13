using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.SettingCharges;

[Authorize]
public class SettingChargesModel(EosDbContext db) : PageModel
{
    public List<MasterSettingCharge> Charges { get; private set; } = new();
    public List<MasterStoneShape> Shapes { get; private set; } = new();
    public List<MasterStone> Stones { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Charges = await db.MasterSettingCharges.OrderBy(c => c.StoneShapeId).ThenBy(c => c.SizeFromMM).ThenBy(c => c.GradeId).ToListAsync();
        Shapes = await db.MasterStoneShapes.Where(s => s.IsActive).ToListAsync();
        Stones = await db.MasterStones.Where(s => s.IsActive).ToListAsync();
    }

    public async Task<IActionResult> OnPostAsync(int StoneShapeId, int StoneId, decimal SizeFromMM, decimal SizeToMM, int GradeId, decimal ChargePerStone, int DomainId)
    {
        db.MasterSettingCharges.Add(new MasterSettingCharge
        {
            DomainId = DomainId, ProcessId = 13, StoneShapeId = StoneShapeId,
            StoneId = StoneId, SizeFromMM = SizeFromMM, SizeToMM = SizeToMM,
            GradeId = GradeId, ChargePerStoneINR = ChargePerStone,
            IsActive = true, EffectiveDate = DateOnly.FromDateTime(DateTime.Today),
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
        TempData["Success"] = "Setting charge added.";
        return RedirectToPage();
    }
}
