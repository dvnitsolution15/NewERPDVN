using DVN.EOS.CustomerRelations.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace DVN.EOS.Web.Pages.Portal.Complaints;
[Authorize]
public class IndexModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<Complaint> Complaints { get; private set; } = new();
    public int TotalCount { get; private set; }
    public async Task OnGetAsync()
    {
        Complaints = await db.Complaints.Where(c => c.TenantId == currentUser.TenantId && !c.IsDeleted).OrderByDescending(c => c.CreatedAt).ToListAsync();
        TotalCount = Complaints.Count;
    }
}