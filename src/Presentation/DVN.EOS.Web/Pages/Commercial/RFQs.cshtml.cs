using DVN.EOS.Commercial.Application;
using DVN.EOS.Commercial.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.Commercial;

[Authorize]
public class RFQsModel(
    IRFQRepository rfqRepo,
    ICurrentUserService currentUser) : PageModel
{
    public List<RFQListItemDto> RFQs { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int ActiveCount { get; private set; }
    public int TotalPages { get; private set; }
    public Dictionary<string, int> PipelineSummary { get; private set; } = new();

    [FromQuery] public string? Search { get; set; }
    [FromQuery] public string? Status { get; set; }
    [FromQuery] public int Page { get; set; } = 1;
    [FromQuery] public int PageSize { get; set; } = 25;

    public async Task OnGetAsync()
    {
        var result = await rfqRepo.GetRFQsAsync(
            currentUser.TenantId, Page, PageSize,
            Search, Status, null, null);

        RFQs = result.Items.ToList();
        TotalCount = result.TotalRecords;
        TotalPages = result.TotalPages;

        // Pipeline summary — count per status
        var statuses = new[] { "New", "Assigned", "CostingInProgress", "Quoted", "Negotiation" };
        foreach (var s in statuses)
        {
            var r = await rfqRepo.GetRFQsAsync(currentUser.TenantId, 1, 1, null, s, null, null);
            if (r.TotalRecords > 0) PipelineSummary[s] = r.TotalRecords;
        }

        ActiveCount = PipelineSummary.Values.Sum();
    }
}
