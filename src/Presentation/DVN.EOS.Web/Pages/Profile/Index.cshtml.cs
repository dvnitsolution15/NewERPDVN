using DVN.EOS.IAM.Application;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace DVN.EOS.Web.Pages.Profile;
[Authorize]
public class IndexModel(EosDbContext db, IUserRepository userRepo, ICurrentUserService currentUser) : PageModel
{
    public string FullName { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string? Department { get; private set; }
    public bool MFAEnabled { get; private set; }
    public DateTimeOffset? LastLogin { get; private set; }
    public List<string> Roles { get; private set; } = new();
    public async Task OnGetAsync()
    {
        var user = await userRepo.GetByIdAsync(currentUser.UserId.Value, currentUser.TenantId);
        if (user is not null) { FullName = user.FullName; Email = user.Email; Department = user.Department; MFAEnabled = user.MFAEnabled; LastLogin = user.LastLoginAt; }
        Roles = currentUser.Roles.ToList();
    }
    public async Task<IActionResult> OnPostUpdateProfileAsync(string fullName, string? department)
    {
        var user = await userRepo.GetByIdAsync(currentUser.UserId.Value, currentUser.TenantId);
        if (user is not null) { user.Update(fullName, department, user.EmployeeId, currentUser.UserId); await userRepo.SaveAsync(user); }
        TempData["Success"] = "Profile updated.";
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostChangePasswordAsync(string currentPassword, string newPassword, string confirmPassword)
    {
        if (newPassword != confirmPassword) { TempData["Error"] = "Passwords do not match."; return RedirectToPage(); }
        var user = await userRepo.GetByIdAsync(currentUser.UserId.Value, currentUser.TenantId);
        if (user is null || !BCrypt.Net.BCrypt.Verify(currentPassword, user.PasswordHash)) { TempData["Error"] = "Current password is incorrect."; return RedirectToPage(); }
        user.ChangePassword(BCrypt.Net.BCrypt.HashPassword(newPassword, 12), currentUser.UserId);
        await userRepo.SaveAsync(user);
        TempData["Success"] = "Password changed successfully.";
        return RedirectToPage();
    }
    public IActionResult OnPostDisableMFA() { TempData["Error"] = "Contact IT Admin to disable MFA."; return RedirectToPage(); }
}