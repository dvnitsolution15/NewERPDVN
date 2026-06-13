using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.Costing;

[Authorize]
public class WorksheetModel : PageModel
{
    public Guid? RfqId { get; private set; }

    public void OnGet(Guid? rfqId)
    {
        RfqId = rfqId;
    }
}
