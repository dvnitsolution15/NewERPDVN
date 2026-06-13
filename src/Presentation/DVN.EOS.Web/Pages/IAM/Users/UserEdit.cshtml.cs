using DVN.EOS.IAM.Application;
using DVN.EOS.IAM.Application.Commands;
using DVN.EOS.IAM.Application.DTOs;
using DVN.EOS.IAM.Application.Queries;
using DVN.EOS.SharedKernel.Application;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.IAM.Users;

[Authorize]
public class UserEditModel(IMediator mediator, IUserRepository userRepo, ICurrentUserService currentUser) : PageModel
{
    public Guid UserId { get; private set; }
    public string FullName { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string? Department { get; private set; }
    public bool IsActive { get; private set; }
    public bool MFAEnabled { get; private set; }
    public DateTimeOffset? LastLoginAt { get; private set; }
    public string? LastLoginIP { get; private set; }
    public List<RoleSummaryDto> AllRoles { get; private set; } = new();
    public List<Guid> UserRoleIds { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        var userResult = await mediator.Send(new GetUserByIdQuery(id));
        if (!userResult.IsSuccess) return NotFound();

        var user = userResult.Value;
        UserId = user.UserId;
        FullName = user.FullName;
        Email = user.Email;
        Department = user.Department;
        IsActive = user.IsActive;
        MFAEnabled = user.MFAEnabled;
        LastLoginAt = user.LastLoginAt;
        LastLoginIP = null;
        UserRoleIds = user.Roles.Select(r => r.RoleId).ToList();

        var rolesResult = await mediator.Send(new GetRolesQuery(1, 100, null));
        if (rolesResult.IsSuccess)
            AllRoles = rolesResult.Value.Items.Select(r => new RoleSummaryDto(r.RoleId, r.RoleCode, r.RoleName)).ToList();

        return Page();
    }

    public async Task<IActionResult> OnPostUpdateAsync(Guid id, string fullName, string? department, List<Guid> roleIds)
    {
        // Update user details
        var updateResult = await mediator.Send(new UpdateUserCommand(id, fullName, department, null));

        // Update roles: revoke all then re-assign
        var user = await userRepo.GetByIdAsync(id, currentUser.TenantId);
        if (user is not null)
        {
            foreach (var existingRole in user.UserRoles.Select(r => r.RoleId).ToList())
            {
                if (!roleIds.Contains(existingRole))
                    user.RevokeRole(existingRole, currentUser.UserId);
            }
            foreach (var newRole in roleIds)
            {
                if (!user.UserRoles.Any(r => r.RoleId == newRole))
                    user.AssignRole(newRole, currentUser.UserId);
            }
            await userRepo.SaveAsync(user);
        }

        TempData["Success"] = "User updated.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostDeactivateAsync(Guid id)
    {
        var result = await mediator.Send(new DeactivateUserCommand(id));
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "User deactivated." : result.Error;
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostActivateAsync(Guid id)
    {
        var user = await userRepo.GetByIdAsync(id, currentUser.TenantId);
        if (user is not null) { user.Activate(currentUser.UserId); await userRepo.SaveAsync(user); }
        TempData["Success"] = "User re-activated.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostResetMFAAsync(Guid id)
    {
        var result = await mediator.Send(new ResetMFACommand(id));
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "MFA reset." : result.Error;
        return RedirectToPage(new { id });
    }
}
