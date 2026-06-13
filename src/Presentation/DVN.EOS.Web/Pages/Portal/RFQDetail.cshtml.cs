using DVN.EOS.Commercial.Application;
using DVN.EOS.Commercial.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.Portal;

[Authorize]
public class PortalRFQDetailModel(IRFQRepository rfqRepo, ICurrentUserService currentUser) : PageModel
{
    public RFQDto? RFQ { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        RFQ = await rfqRepo.GetDetailAsync(id, currentUser.TenantId);
        if (RFQ is null) return NotFound();
        return Page();
    }
}
