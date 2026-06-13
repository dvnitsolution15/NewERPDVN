using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Commercial.Inquiries;

[Authorize]
public class InquiriesModel(EosDbContext db) : PageModel
{
    public List<SalesInquiry> Inquiries { get; private set; } = new();
    public int Total { get; private set; }
    public string? Search { get; private set; }
    public string? Status { get; private set; }

    public async Task OnGetAsync(string? search, string? status)
    {
        Search = search; Status = status;
        var q = db.SalesInquiries.Include(i => i.Specs).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(i => i.CustomerName.Contains(search) || (i.CustomerEmail != null && i.CustomerEmail.Contains(search)) || (i.CustomerPhone != null && i.CustomerPhone.Contains(search)) || i.InquiryNo.Contains(search));
        if (!string.IsNullOrWhiteSpace(status))
            q = q.Where(i => i.Status == status);
        Total = await q.CountAsync();
        Inquiries = await q.OrderByDescending(i => i.CreatedAt).Take(50).ToListAsync();
    }
}
