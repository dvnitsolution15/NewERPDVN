using DVN.EOS.IAM.Application;
using DVN.EOS.IAM.Application.DTOs;
using DVN.EOS.IAM.Application.Queries;
using DVN.EOS.SharedKernel.Application;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.IAM;

[Authorize]
public class UsersModel(IMediator mediator, ICurrentUserService currentUser) : PageModel
{
    public List<UserListItemDto> Users { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int ActiveCount { get; private set; }
    public int TotalPages { get; private set; }

    [FromQuery] public string? Search { get; set; }
    [FromQuery] public bool? IsActive { get; set; }
    [FromQuery] public string? Department { get; set; }
    [FromQuery] public int Page { get; set; } = 1;

    public async Task OnGetAsync()
    {
        var result = await mediator.Send(
            new GetUsersQuery(Page, 25, Search, IsActive, Department));

        if (result.IsSuccess)
        {
            Users = result.Value.Items.ToList();
            TotalCount = result.Value.TotalRecords;
            TotalPages = result.Value.TotalPages;
        }

        var active = await mediator.Send(new GetUsersQuery(1, 1, null, true, null));
        if (active.IsSuccess) ActiveCount = active.Value.TotalRecords;
    }
}
