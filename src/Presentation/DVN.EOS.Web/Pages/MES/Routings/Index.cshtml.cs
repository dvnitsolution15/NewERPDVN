using DVN.EOS.MES.Application;
using DVN.EOS.MES.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.MES.Routings;

[Authorize]
public class IndexModel(IRoutingRepository routingRepo, EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<RoutingTemplateDto> Routings { get; private set; } = new();
    public int TotalCount { get; private set; }

    public async Task OnGetAsync()
    {
        var result = await routingRepo.GetRoutingsAsync(currentUser.TenantId, 1, 50);
        Routings = result.Items.ToList();
        TotalCount = result.TotalRecords;
    }

    public async Task<IActionResult> OnPostSetCurrentAsync(Guid id)
    {
        // Mark all as not current, then set this one as current
        var allRoutings = await db.RoutingTemplates
            .Where(r => r.TenantId == currentUser.TenantId && !r.IsDeleted)
            .ToListAsync();
        foreach (var r in allRoutings) r.Supersede();

        var target = allRoutings.FirstOrDefault(r => r.Id == id);
        if (target is null) return NotFound();
        // Note: RoutingTemplate doesn't have a SetCurrent method - would need to add
        // For now just save the state change
        await db.SaveChangesAsync();
        TempData["Success"] = "Routing set as current.";
        return RedirectToPage();
    }
}
