using DVN.EOS.Commercial.Application;
using DVN.EOS.Commercial.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.Commercial;

[Authorize]
public class OrdersModel(
    ISalesOrderRepository orderRepo,
    ICurrentUserService currentUser) : PageModel
{
    public List<SalesOrderDto> Orders { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int ActiveCount { get; private set; }
    public int TotalPages { get; private set; }
    public Dictionary<string, int> StatusSummary { get; private set; } = new();

    [FromQuery] public string? Search { get; set; }
    [FromQuery] public string? Status { get; set; }
    [FromQuery] public int Page { get; set; } = 1;
    [FromQuery] public int PageSize { get; set; } = 25;

    public async Task OnGetAsync()
    {
        var result = await orderRepo.GetOrdersAsync(
            currentUser.TenantId, Page, PageSize, Search, Status, null, null);
        Orders = result.Items.ToList();
        TotalCount = result.TotalRecords;
        TotalPages = result.TotalPages;

        var activeStatuses = new[] { "Draft", "Confirmed", "InProduction", "QCPassed", "ReadyForDispatch", "Dispatched" };
        foreach (var s in activeStatuses)
        {
            var r = await orderRepo.GetOrdersAsync(currentUser.TenantId, 1, 1, null, s, null, null);
            if (r.TotalRecords > 0) StatusSummary[s] = r.TotalRecords;
        }
        ActiveCount = StatusSummary.Values.Sum();
    }
}
