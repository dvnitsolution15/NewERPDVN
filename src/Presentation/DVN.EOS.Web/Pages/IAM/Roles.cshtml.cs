using DVN.EOS.IAM.Application.DTOs;
using DVN.EOS.IAM.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.IAM;

[Authorize]
public class RolesModel(IMediator mediator) : PageModel
{
    public List<RoleDto> Roles { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var result = await mediator.Send(new GetRolesQuery(1, 100, null));
        if (result.IsSuccess) Roles = result.Value.Items.ToList();
    }
}
