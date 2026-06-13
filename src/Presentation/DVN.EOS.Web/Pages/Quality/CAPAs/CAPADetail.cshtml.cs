using DVN.EOS.Quality.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace DVN.EOS.Web.Pages.Quality.CAPAs;
[Authorize]
public class CAPADetailModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public CAPA? CAPA { get; private set; }
    public async Task<IActionResult> OnGetAsync(Guid id) { CAPA = await db.CAPAs.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == currentUser.TenantId); return CAPA is null ? NotFound() : Page(); }
    public async Task<IActionResult> OnPostCloseAsync(Guid id, string evidence) { var c = await db.CAPAs.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId); if (c is null) return NotFound(); c.Close(evidence, currentUser.UserId); await db.SaveChangesAsync(); TempData["Success"] = "CAPA closed successfully."; return RedirectToPage(new { id }); }
}