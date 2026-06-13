using DVN.EOS.Quality.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace DVN.EOS.Web.Pages.Quality.Inspections;
[Authorize]
public class InspectionDetailModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public QualityInspection? Inspection { get; private set; }
    public async Task<IActionResult> OnGetAsync(Guid id) { Inspection = await db.QualityInspections.Include(i => i.Criteria).Include(i => i.Defects).FirstOrDefaultAsync(i => i.Id == id && i.TenantId == currentUser.TenantId); return Inspection is null ? NotFound() : Page(); }
    public async Task<IActionResult> OnPostPassAsync(Guid id) { var insp = await db.QualityInspections.FirstOrDefaultAsync(i => i.Id == id && i.TenantId == currentUser.TenantId); if (insp is null) return NotFound(); insp.RecordResult(InspectionResult.Pass, currentUser.UserId); await db.SaveChangesAsync(); TempData["Success"] = "Inspection passed."; return RedirectToPage(new { id }); }
    public async Task<IActionResult> OnPostFailAsync(Guid id) { var insp = await db.QualityInspections.FirstOrDefaultAsync(i => i.Id == id && i.TenantId == currentUser.TenantId); if (insp is null) return NotFound(); insp.RecordResult(InspectionResult.Fail, currentUser.UserId); await db.SaveChangesAsync(); TempData["Error"] = "Inspection failed. Review defects and plan corrective action."; return RedirectToPage(new { id }); }
}