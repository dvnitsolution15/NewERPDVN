using DVN.EOS.Notifications.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace DVN.EOS.Web.Pages.Notifications;
[Authorize]
public class IndexModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<InAppNotification> Notifications { get; private set; } = new();
    public int UnreadCount { get; private set; }
    public async Task OnGetAsync()
    {
        Notifications = await db.InAppNotifications.Where(n => n.TenantId == currentUser.TenantId && n.RecipientUserId == currentUser.UserId).OrderByDescending(n => n.CreatedAt).Take(50).ToListAsync();
        UnreadCount = Notifications.Count(n => !n.IsRead);
    }
    public async Task<IActionResult> OnPostMarkReadAsync(Guid id) { var n = await db.InAppNotifications.FirstOrDefaultAsync(x => x.Id == id && x.RecipientUserId == currentUser.UserId); if (n is not null) { n.MarkRead(); await db.SaveChangesAsync(); } return RedirectToPage(); }
    public async Task<IActionResult> OnPostMarkAllAsync() { var unread = await db.InAppNotifications.Where(n => n.TenantId == currentUser.TenantId && n.RecipientUserId == currentUser.UserId && !n.IsRead).ToListAsync(); foreach (var n in unread) n.MarkRead(); await db.SaveChangesAsync(); TempData["Success"] = "All notifications marked as read."; return RedirectToPage(); }
}