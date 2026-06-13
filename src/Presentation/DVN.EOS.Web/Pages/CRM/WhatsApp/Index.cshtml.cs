using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.CRM.WhatsApp;

[Authorize]
public class IndexModel : PageModel
{
    public void OnGet() { }
}
