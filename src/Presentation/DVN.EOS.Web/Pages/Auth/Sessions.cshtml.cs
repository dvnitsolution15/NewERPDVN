using DVN.EOS.IAM.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace DVN.EOS.Web.Pages.Auth;
[Authorize]
public class SessionsModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<UserSession> Sessions { get; private set; } = new();
    public async Task OnGetAsync() { Sessions = await db.UserSessions.Where(s => s.UserId == currentUser.UserId.Value).OrderByDescending(s => s.LastActivityAt).Take(20).ToListAsync(); }
    public async Task<IActionResult> OnPostRevokeAsync(Guid sessionId) { var s = await db.UserSessions.FirstOrDefaultAsync(x => x.Id == sessionId && x.UserId == currentUser.UserId.Value); if (s is not null) { s.Revoke(); await db.SaveChangesAsync(); } TempData["Success"] = "Session revoked."; return RedirectToPage(); }
    public async Task<IActionResult> OnPostRevokeAllAsync() { var others = await db.UserSessions.Where(s => s.UserId == currentUser.UserId.Value && !s.IsRevoked).ToListAsync(); foreach (var s in others) s.Revoke(); await db.SaveChangesAsync(); TempData["Success"] = "All other sessions revoked."; return RedirectToPage(); }
}