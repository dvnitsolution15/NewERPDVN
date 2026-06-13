using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Middleware;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Api.Controllers;

[Route("api/v1/notifications")]
public class NotificationsApiController(EosDbContext db, ICurrentUserService currentUser) : BaseApiController
{
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
    {
        var q = db.InAppNotifications
            .Where(n => n.TenantId == currentUser.TenantId &&
                       n.RecipientUserId == currentUser.UserId);

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(n => n.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(n => new { n.Id, n.Title, n.Body, n.ActionUrl, n.IsRead, n.CreatedAt })
            .ToListAsync(ct);

        return PagedOk(new PagedResult<object>(items.Cast<object>().ToList(), page, pageSize, total));
    }

    [HttpPatch("{id:guid}/read")]
    [Authorize]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct = default)
    {
        var notif = await db.InAppNotifications
            .FirstOrDefaultAsync(n => n.Id == id && n.RecipientUserId == currentUser.UserId, ct);
        if (notif is null) return ApiNotFound("Notification", id);
        notif.MarkRead();
        await db.SaveChangesAsync(ct);
        return ApiNoContent();
    }

    [HttpPatch("read-all")]
    [Authorize]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct = default)
    {
        var unread = await db.InAppNotifications
            .Where(n => n.TenantId == currentUser.TenantId &&
                       n.RecipientUserId == currentUser.UserId && !n.IsRead)
            .ToListAsync(ct);
        foreach (var n in unread) n.MarkRead();
        await db.SaveChangesAsync(ct);
        return ApiOk(new { MarkedRead = unread.Count });
    }

    [HttpGet("unread-count")]
    [Authorize]
    public async Task<IActionResult> GetUnreadCount(CancellationToken ct = default)
    {
        var count = await db.InAppNotifications
            .CountAsync(n => n.TenantId == currentUser.TenantId &&
                            n.RecipientUserId == currentUser.UserId && !n.IsRead, ct);
        return ApiOk(new { Count = count });
    }
}
