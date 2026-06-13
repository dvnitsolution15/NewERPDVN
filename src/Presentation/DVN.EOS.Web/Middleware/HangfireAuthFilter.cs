using Hangfire.Dashboard;

namespace DVN.EOS.Web.Middleware;

public class HangfireDashboardAuthFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        // Only IT Admin can access Hangfire dashboard
        return httpContext.User.Identity?.IsAuthenticated == true
            && httpContext.User.IsInRole("ROLE_IT_ADMIN");
    }
}
