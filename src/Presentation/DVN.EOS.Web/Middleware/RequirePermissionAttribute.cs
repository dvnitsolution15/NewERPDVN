using DVN.EOS.SharedKernel.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DVN.EOS.Web.Middleware;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
public class RequirePermissionAttribute(string permissionCode) : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (!context.HttpContext.User.Identity?.IsAuthenticated ?? true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var currentUser = context.HttpContext.RequestServices
            .GetRequiredService<ICurrentUserService>();

        if (!currentUser.HasPermission(permissionCode))
        {
            context.Result = new ObjectResult(new
            {
                success = false,
                error = new
                {
                    code = "FORBIDDEN",
                    message = $"Permission '{permissionCode}' is required for this action."
                }
            })
            { StatusCode = StatusCodes.Status403Forbidden };
        }
    }
}
