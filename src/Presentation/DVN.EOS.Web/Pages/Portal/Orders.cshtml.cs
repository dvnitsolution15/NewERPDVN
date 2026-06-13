using DVN.EOS.Commercial.Application;
using DVN.EOS.Commercial.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.Portal;

[Authorize]
public class PortalOrdersModel(ISalesOrderRepository orderRepo, ICurrentUserService currentUser) : PageModel
{
    public List<SalesOrderDto> Orders { get; private set; } = new();
    public int TotalCount { get; private set; }
    [FromQuery] public string? Status { get; set; }
    [FromQuery] public int Page { get; set; } = 1;

    public async Task OnGetAsync()
    {
        var result = await orderRepo.GetOrdersAsync(currentUser.TenantId, Page, 25, null, Status, null, null);
        Orders = result.Items.ToList();
        TotalCount = result.TotalRecords;
    }
}
