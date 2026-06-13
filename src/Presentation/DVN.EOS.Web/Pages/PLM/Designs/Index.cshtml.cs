using DVN.EOS.PLM.Application;
using DVN.EOS.PLM.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.PLM.Designs;

[Authorize]
public class IndexModel(
    IDesignMasterRepository repo,
    ICurrentUserService currentUser) : PageModel
{
    public List<DesignListDto> Designs { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int TotalPages { get; private set; }

    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public int? CategoryFilter { get; set; }
    [BindProperty(SupportsGet = true)] public int? StatusFilter { get; set; }
    [BindProperty(SupportsGet = true)] public int Page { get; set; } = 1;

    private const int PageSize = 20;

    public async Task<IActionResult> OnGetAsync()
    {
        var (items, total) = await repo.GetPagedAsync(
            currentUser.TenantId.Value, Page, PageSize,
            Search, CategoryFilter, StatusFilter);

        Designs = items;
        TotalCount = total;
        TotalPages = (int)Math.Ceiling(total / (double)PageSize);
        return Page();
    }
}
