using DVN.EOS.IAM.Application.Commands;
using DVN.EOS.IAM.Application.DTOs;
using DVN.EOS.IAM.Application.Queries;
using DVN.EOS.SharedKernel.Application;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.IAM.Roles;

[Authorize]
public class RoleEditModel(IMediator mediator, ICurrentUserService currentUser) : PageModel
{
    public RoleDto? Role { get; private set; }
    public List<PermissionDto> AllPermissions { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        var rolesResult = await mediator.Send(new GetRolesQuery(1, 100, null));
        if (!rolesResult.IsSuccess) return NotFound();
        Role = rolesResult.Value.Items.FirstOrDefault(r => r.RoleId == id);
        if (Role is null) return NotFound();

        var permsResult = await mediator.Send(new GetPermissionsQuery());
        if (permsResult.IsSuccess) AllPermissions = permsResult.Value;
        return Page();
    }

    public async Task<IActionResult> OnPostUpdatePermissionsAsync(Guid roleId, List<Guid> permissionIds)
    {
        var result = await mediator.Send(new UpdateRolePermissionsCommand(roleId, permissionIds));
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess
            ? $"Role permissions updated ({permissionIds.Count} permissions)."
            : result.Error;
        return RedirectToPage(new { id = roleId });
    }
}
