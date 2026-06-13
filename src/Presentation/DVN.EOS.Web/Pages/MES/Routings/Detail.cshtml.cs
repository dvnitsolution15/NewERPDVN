using DVN.EOS.MES.Application;
using DVN.EOS.MES.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
namespace DVN.EOS.Web.Pages.MES.Routings;
[Authorize]
public class DetailModel(IRoutingRepository routingRepo, ICurrentUserService currentUser) : PageModel
{
    public RoutingTemplateDto? Routing { get; private set; }
    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        var result = await routingRepo.GetRoutingsAsync(currentUser.TenantId, 1, 100);
        Routing = result.Items.FirstOrDefault(r => r.RoutingId == id);
        return Routing is null ? NotFound() : Page();
    }
}