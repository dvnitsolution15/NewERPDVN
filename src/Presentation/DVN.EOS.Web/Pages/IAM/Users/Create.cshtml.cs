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
public class CreateModel(IMediator mediator, ICurrentUserService currentUser) : PageModel
{
    [BindProperty] public string FullName { get; set; } = "";
    [BindProperty] public string Email { get; set; } = "";
    [BindProperty] public string? Department { get; set; }
    [BindProperty] public string? TemporaryPassword { get; set; }
    [BindProperty] public List<Guid> SelectedRoleIds { get; set; } = new();

    public List<RoleSummaryDto> AvailableRoles { get; private set; } = new();

    public async Task OnGetAsync()
    {
        await LoadRoles();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            await LoadRoles();
            return Page();
        }

        var result = await mediator.Send(new CreateUserCommand(
            Email, FullName, Department, null, SelectedRoleIds, TemporaryPassword));

        if (result.IsSuccess)
        {
            TempData["Success"] = $"User '{FullName}' created. Activation email sent to {Email}.";
            return RedirectToPage("/IAM/Users");
        }

        TempData["Error"] = result.Error;
        await LoadRoles();
        return Page();
    }

    private async Task LoadRoles()
    {
        var rolesResult = await mediator.Send(new GetRolesQuery(1, 100, null));
        if (rolesResult.IsSuccess)
            AvailableRoles = rolesResult.Value.Items
                .Select(r => new RoleSummaryDto(r.RoleId, r.RoleCode, r.RoleName))
                .ToList();
    }
}
