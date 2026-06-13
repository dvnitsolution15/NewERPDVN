using DVN.EOS.MetalAccounting.Application;
using DVN.EOS.MetalAccounting.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.Metal;

[Authorize]
public class BalancesModel(
    IMetalLedgerRepository metalRepo,
    ICurrentUserService currentUser) : PageModel
{
    public List<MetalBalanceDto> Balances { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Balances = await metalRepo.GetAllBalancesAsync(currentUser.TenantId);
    }
}
