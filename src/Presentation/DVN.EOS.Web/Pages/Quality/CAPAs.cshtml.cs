using DVN.EOS.Quality.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Quality;

[Authorize]
public class CAPAsModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<CAPA> CAPAs { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int OpenCount { get; private set; }
    public int OverdueCount { get; private set; }

    public async Task OnGetAsync()
    {
        CAPAs = await db.CAPAs
            .Where(c => c.TenantId == currentUser.TenantId)
            .OrderBy(c => c.TargetDate)
            .Take(50).ToListAsync();

        TotalCount = CAPAs.Count;
        OpenCount = CAPAs.Count(c => c.Status != CAPAStatus.Closed);
        OverdueCount = CAPAs.Count(c =>
            c.Status != CAPAStatus.Closed &&
            c.TargetDate < DateOnly.FromDateTime(DateTime.UtcNow));
    }
}
