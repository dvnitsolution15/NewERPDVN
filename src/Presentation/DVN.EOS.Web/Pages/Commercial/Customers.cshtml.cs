using DVN.EOS.CustomerRelations.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Commercial;

[Authorize]
public class CustomersModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<Customer> Customers { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int OnHoldCount { get; private set; }

    [FromQuery] public string? Search { get; set; }
    [FromQuery] public string? Tier { get; set; }
    [FromQuery] public int Page { get; set; } = 1;

    public async Task OnGetAsync()
    {
        var q = db.Customers.Where(c => c.TenantId == currentUser.TenantId && !c.IsDeleted);
        if (!string.IsNullOrWhiteSpace(Search))
            q = q.Where(c => c.LegalName.Contains(Search) || c.CustomerCode.Contains(Search));
        if (!string.IsNullOrWhiteSpace(Tier) && Enum.TryParse<CustomerTier>(Tier, out var tier))
            q = q.Where(c => c.Tier == tier);

        TotalCount = await q.CountAsync();
        Customers = await q.OrderBy(c => c.LegalName).Skip((Page - 1) * 25).Take(25).ToListAsync();
        OnHoldCount = await db.Customers.CountAsync(c => c.TenantId == currentUser.TenantId && c.IsOnCreditHold && !c.IsDeleted);
    }
}
