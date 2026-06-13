using DVN.EOS.Platform.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.System;

[Authorize]
public class AuditLogModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<SystemAuditEntry> Entries { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int TotalPages { get; private set; }

    [FromQuery] public string? EntityType { get; set; }
    [FromQuery] public string? Search { get; set; }
    [FromQuery] public DateTimeOffset? FromDate { get; set; }
    [FromQuery] public DateTimeOffset? ToDate { get; set; }
    [FromQuery] public int Page { get; set; } = 1;

    public async Task OnGetAsync()
    {
        var q = db.SystemAuditLog.Where(a => a.TenantId == currentUser.TenantId);
        if (!string.IsNullOrWhiteSpace(EntityType)) q = q.Where(a => a.EntityType == EntityType);
        if (!string.IsNullOrWhiteSpace(Search)) q = q.Where(a => a.EntityId.Contains(Search) || a.Action.Contains(Search));
        if (FromDate.HasValue) q = q.Where(a => a.ChangedAt >= FromDate.Value);
        if (ToDate.HasValue) q = q.Where(a => a.ChangedAt <= ToDate.Value);

        TotalCount = await q.CountAsync();
        TotalPages = (int)Math.Ceiling((double)TotalCount / 50);
        Entries = await q.OrderByDescending(a => a.ChangedAt)
            .Skip((Page - 1) * 50).Take(50).ToListAsync();
    }
}
