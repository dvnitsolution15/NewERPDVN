using DVN.EOS.Procurement.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Procurement;

[Authorize]
public class PurchaseRequestsModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<PRRow> PRs { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var tenantId = currentUser.TenantId;

        var prs = await db.PurchaseRequests
            .Include(p => p.Lines)
            .Where(p => p.TenantId == tenantId)
            .OrderByDescending(p => p.CreatedAt)
            .Take(200)
            .ToListAsync();

        PRs = prs.Select(p => new PRRow(
            p.Id,
            p.PRNumber,
            p.CreatedBy.Value.ToString()[..8],
            p.Lines.Count,
            p.Priority.ToString(),
            p.Status.ToString(),
            p.Lines.Any() ? (DateOnly?)p.Lines.Min(l => l.RequiredByDate) : null,
            p.CreatedAt)).ToList();
    }

    public record PRRow(
        Guid Id, string PRNumber, string RequestedBy, int LineCount,
        string Priority, string Status,
        DateOnly? RequiredByDate, DateTimeOffset CreatedAt);
}
