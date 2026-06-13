using DVN.EOS.Finance.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Finance;

[Authorize]
public class InvoicesModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<CustomerInvoice> Invoices { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int OverdueCount { get; private set; }
    public decimal OverdueAmount { get; private set; }
    public decimal TotalOutstanding { get; private set; }
    public decimal PaidThisMonth { get; private set; }

    [FromQuery] public string? Search { get; set; }
    [FromQuery] public string? Status { get; set; }
    [FromQuery] public int Page { get; set; } = 1;

    public async Task OnGetAsync()
    {
        var q = db.CustomerInvoices.Where(i => i.TenantId == currentUser.TenantId && !i.IsDeleted);
        if (!string.IsNullOrWhiteSpace(Search))
            q = q.Where(i => i.InvoiceNumber.Contains(Search));
        if (!string.IsNullOrWhiteSpace(Status) && Enum.TryParse<InvoiceStatus>(Status, out var status))
            q = q.Where(i => i.Status == status);

        TotalCount = await q.CountAsync();
        Invoices = await q.OrderByDescending(i => i.InvoiceDate)
            .Skip((Page - 1) * 25).Take(25).ToListAsync();

        var overdue = await db.CustomerInvoices
            .Where(i => i.TenantId == currentUser.TenantId &&
                       i.Status == InvoiceStatus.Overdue && !i.IsDeleted)
            .ToListAsync();
        OverdueCount = overdue.Count;
        OverdueAmount = overdue.Sum(i => i.OutstandingAmount);

        TotalOutstanding = await db.CustomerInvoices
            .Where(i => i.TenantId == currentUser.TenantId && !i.IsDeleted &&
                       i.Status != InvoiceStatus.Paid && i.Status != InvoiceStatus.Reversed)
            .SumAsync(i => (decimal?)(i.TotalAmount - i.PaidAmount)) ?? 0;

        var monthStart = DateOnly.FromDateTime(new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1));
        PaidThisMonth = await db.CustomerInvoices
            .Where(i => i.TenantId == currentUser.TenantId &&
                       i.Status == InvoiceStatus.Paid &&
                       i.InvoiceDate >= monthStart)
            .SumAsync(i => (decimal?)i.TotalAmount) ?? 0;
    }
}
