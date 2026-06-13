using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.Auth;

[AllowAnonymous]
public class LoginModel : PageModel
{
    public void OnGet() { }
}
