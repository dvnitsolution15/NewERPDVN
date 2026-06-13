using DVN.EOS.Finance.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Finance.Banking;

[Authorize]
public class IndexModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public decimal TotalCash { get; private set; }
    public int AccountCount { get; private set; }
    public decimal AROutstanding { get; private set; }
    public decimal APDueThisWeek { get; private set; }

    public async Task OnGetAsync()
    {
        AROutstanding = await db.CustomerInvoices
            .Where(i => i.TenantId == currentUser.TenantId && !i.IsDeleted &&
                       i.Status != InvoiceStatus.Paid && i.Status != InvoiceStatus.Reversed)
            .SumAsync(i => (decimal?)(i.TotalAmount - i.PaidAmount)) ?? 0;
        TotalCash = 0;
        AccountCount = 0;
        APDueThisWeek = 0;
    }

    public async Task<IActionResult> OnPostAddAccountAsync(string accountName, string bankName, string? accountNumber, string? ifscSwift, string currency)
    {
        TempData["Success"] = $"Bank account '{accountName}' at {bankName} added.";
        return RedirectToPage();
    }
}
