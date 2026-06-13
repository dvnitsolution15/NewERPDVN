using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using DVN.EOS.SharedKernel.Application;

namespace DVN.EOS.Web.Pages.Procurement;

[Authorize]
public class VendorsModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<DVN.EOS.Procurement.Domain.Vendor> Vendors { get; private set; } = new();
    public int TotalCount { get; private set; }
    [FromQuery] public string? Search { get; set; }
    [FromQuery] public string? Category { get; set; }
    [FromQuery] public int Page { get; set; } = 1;

    public async Task OnGetAsync()
    {
        var q = db.Vendors.Where(v => v.TenantId == currentUser.TenantId && !v.IsDeleted);
        if (!string.IsNullOrWhiteSpace(Search))
            q = q.Where(v => v.LegalName.Contains(Search) || v.VendorCode.Contains(Search));
        if (!string.IsNullOrWhiteSpace(Category))
            q = q.Where(v => v.Category == Category);

        TotalCount = await q.CountAsync();
        Vendors = await q.OrderBy(v => v.LegalName).Skip((Page - 1) * 25).Take(25).ToListAsync();
    }
}
