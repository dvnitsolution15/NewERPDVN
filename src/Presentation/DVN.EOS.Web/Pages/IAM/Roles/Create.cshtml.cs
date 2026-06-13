using DVN.EOS.IAM.Application.Commands;
using DVN.EOS.IAM.Application.DTOs;
using DVN.EOS.IAM.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.IAM.Roles;

[Authorize]
public class CreateModel(EosDbContext db, IMediator mediator, ICurrentUserService currentUser) : PageModel
{
    [BindProperty] public string RoleCode { get; set; } = "";
    [BindProperty] public string RoleName { get; set; } = "";
    [BindProperty] public string? Description { get; set; }
    [BindProperty] public bool IsMFARequired { get; set; }
    [BindProperty] public List<Guid> SelectedPermissionIds { get; set; } = new();

    public Dictionary<string, List<Permission>> PermissionGroups { get; private set; } = new();

    public async Task OnGetAsync()
    {
        await LoadPermissions();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(RoleCode) || string.IsNullOrWhiteSpace(RoleName))
        {
            TempData["Error"] = "Role Code and Role Name are required.";
            await LoadPermissions();
            return Page();
        }

        var result = await mediator.Send(new CreateRoleCommand(
            RoleCode: RoleCode.Trim().ToUpperInvariant(),
            RoleName: RoleName.Trim(),
            Description: Description,
            IsMFARequired: IsMFARequired,
            PermissionIds: SelectedPermissionIds));

        if (result.IsSuccess)
        {
            TempData["Success"] = $"Role '{RoleName}' created successfully.";
            return RedirectToPage("/IAM/Roles");
        }

        TempData["Error"] = result.Error;
        await LoadPermissions();
        return Page();
    }

    private async Task LoadPermissions()
    {
        var allPerms = await db.Permissions.OrderBy(p => p.Module).ThenBy(p => p.Resource).ToListAsync();
        PermissionGroups = allPerms
            .GroupBy(p => p.Module.ToUpperInvariant())
            .ToDictionary(g => g.Key, g => g.ToList());
    }
}
