using DVN.EOS.Commercial.Application;
using DVN.EOS.Commercial.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.Portal;

[Authorize]
public class PortalRFQsModel(IRFQRepository rfqRepo, ICurrentUserService currentUser) : PageModel
{
    public List<RFQListItemDto> RFQs { get; private set; } = new();
    public int TotalCount { get; private set; }

    public async Task OnGetAsync()
    {
        var result = await rfqRepo.GetRFQsAsync(currentUser.TenantId, 1, 50, null, null, null, null);
        RFQs = result.Items.ToList();
        TotalCount = result.TotalRecords;
    }
}
