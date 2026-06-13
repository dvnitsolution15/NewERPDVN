using DVN.EOS.CustomerRelations.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Commercial.Complaints;

[Authorize]
public class IndexModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<Complaint> Complaints { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int OpenCount { get; private set; }
    public int OverdueCount { get; private set; }
    [FromQuery] public string? Status { get; set; }

    public async Task OnGetAsync()
    {
        var q = db.Complaints.Where(c => c.TenantId == currentUser.TenantId && !c.IsDeleted);
        if (!string.IsNullOrWhiteSpace(Status) && Enum.TryParse<ComplaintStatus>(Status, out var s))
            q = q.Where(c => c.Status == s);

        TotalCount = await q.CountAsync();
        Complaints = await q.OrderByDescending(c => c.CreatedAt).Take(50).ToListAsync();

        OpenCount = await db.Complaints.CountAsync(c =>
            c.TenantId == currentUser.TenantId && !c.IsDeleted &&
            c.Status != ComplaintStatus.ClosedResolved &&
            c.Status != ComplaintStatus.ClosedNoAction);
        OverdueCount = 0; // Would need a due date field to calculate
    }
}
