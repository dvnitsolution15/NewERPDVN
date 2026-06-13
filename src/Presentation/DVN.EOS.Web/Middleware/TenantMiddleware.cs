using DVN.EOS.SharedKernel.Application;

namespace DVN.EOS.Web.Middleware;

public class TenantMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ICurrentUserService currentUser)
    {
        // Tenant is resolved from JWT claim — no action needed here
        // This middleware can enforce that all authenticated requests have a valid TenantId
        if (context.User.Identity?.IsAuthenticated == true)
        {
            if (currentUser.TenantId == DVN.EOS.SharedKernel.Primitives.TenantId.Empty
                && !currentUser.IsSystemAccount)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new
                {
                    success = false,
                    error = new { code = "INVALID_TENANT", message = "Tenant context could not be resolved." }
                });
                return;
            }
        }

        await next(context);
    }
}
