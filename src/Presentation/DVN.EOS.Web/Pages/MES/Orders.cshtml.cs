using DVN.EOS.MES.Application;
using DVN.EOS.MES.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.MES;

[Authorize]
public class OrdersModel(
    IProductionOrderRepository productionRepo,
    ICurrentUserService currentUser) : PageModel
{
    public List<ProductionOrderDto> Orders { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int ActiveCount { get; private set; }

    [FromQuery] public string? Status { get; set; }
    [FromQuery] public int Page { get; set; } = 1;

    public async Task OnGetAsync()
    {
        var result = await productionRepo.GetOrdersAsync(
            currentUser.TenantId, Page, 25, Status, null);
        Orders = result.Items.ToList();
        TotalCount = result.TotalRecords;

        var active = await productionRepo.GetOrdersAsync(currentUser.TenantId, 1, 1, "InProgress", null);
        ActiveCount = active.TotalRecords;
    }
}
