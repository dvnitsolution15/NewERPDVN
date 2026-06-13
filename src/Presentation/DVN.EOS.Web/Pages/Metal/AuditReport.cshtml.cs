using DVN.EOS.MetalAccounting.Application;
using DVN.EOS.MetalAccounting.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.Metal;

[Authorize]
public class AuditReportModel(
    IMetalLedgerRepository metalRepo,
    ICurrentUserService currentUser) : PageModel
{
    public MetalAuditReportDto? Report { get; private set; }

    [FromQuery] public string MetalType { get; set; } = "Gold";
    [FromQuery] public decimal Karat { get; set; } = 750;
    [FromQuery] public DateTimeOffset FromDate { get; set; } = DateTimeOffset.UtcNow.AddMonths(-1);
    [FromQuery] public DateTimeOffset ToDate { get; set; } = DateTimeOffset.UtcNow;

    public async Task OnGetAsync()
    {
        if (Request.Query.ContainsKey("metalType"))
        {
            Report = await metalRepo.GetAuditReportAsync(
                currentUser.TenantId, MetalType, Karat, FromDate, ToDate);
        }
    }
}
