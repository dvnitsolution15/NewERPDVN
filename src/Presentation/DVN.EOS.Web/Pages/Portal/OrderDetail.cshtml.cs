using DVN.EOS.Commercial.Application;
using DVN.EOS.Commercial.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.Portal;

[Authorize]
public class PortalOrderDetailModel(ISalesOrderRepository orderRepo, ICurrentUserService currentUser) : PageModel
{
    public SalesOrderDetailDto? Order { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        Order = await orderRepo.GetDetailAsync(id, currentUser.TenantId);
        if (Order is null) return NotFound();
        return Page();
    }
}
