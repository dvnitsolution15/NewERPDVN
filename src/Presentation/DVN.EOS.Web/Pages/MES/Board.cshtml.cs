using DVN.EOS.MES.Application;
using DVN.EOS.MES.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.MES;

[Authorize]
public class BoardModel(
    IProductionOrderRepository productionRepo,
    ICurrentUserService currentUser) : PageModel
{
    public IReadOnlyList<ProductionBoardItemDto> Items { get; private set; } = Array.Empty<ProductionBoardItemDto>();

    public async Task OnGetAsync()
    {
        Items = await productionRepo.GetBoardAsync(currentUser.TenantId);
    }
}
