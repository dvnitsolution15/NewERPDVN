using DVN.EOS.MetalAccounting.Application;
using DVN.EOS.MetalAccounting.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.Metal;

[Authorize]
public class LedgerModel(
    IMetalLedgerRepository metalRepo,
    ICurrentUserService currentUser) : PageModel
{
    public List<MetalLedgerEntryDto> Entries { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int TotalPages { get; private set; }

    [FromQuery] public string? MetalType { get; set; }
    [FromQuery] public decimal? Karat { get; set; }
    [FromQuery] public string? MovementType { get; set; }
    [FromQuery] public DateTimeOffset? FromDate { get; set; }
    [FromQuery] public DateTimeOffset? ToDate { get; set; }
    [FromQuery] public int Page { get; set; } = 1;

    public async Task OnGetAsync()
    {
        var result = await metalRepo.GetEntriesAsync(
            currentUser.TenantId, MetalType, Karat, MovementType,
            FromDate, ToDate, Page, 50);
        Entries = result.Items.ToList();
        TotalCount = result.TotalRecords;
        TotalPages = result.TotalPages;
    }
}
