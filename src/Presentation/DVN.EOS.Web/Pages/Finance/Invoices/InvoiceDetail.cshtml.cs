using DVN.EOS.Finance.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Finance.Invoices;

[Authorize]
public class InvoiceDetailModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public CustomerInvoice? Invoice { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        Invoice = await db.CustomerInvoices.FirstOrDefaultAsync(i => i.Id == id && i.TenantId == currentUser.TenantId && !i.IsDeleted);
        if (Invoice is null) return NotFound();
        return Page();
    }

    public async Task<IActionResult> OnPostApproveAsync(Guid id)
    {
        var inv = await db.CustomerInvoices.FirstOrDefaultAsync(i => i.Id == id && i.TenantId == currentUser.TenantId);
        if (inv is null) return NotFound();
        inv.Post(Guid.NewGuid(), currentUser.UserId);
        await db.SaveChangesAsync();
        TempData["Success"] = "Invoice posted to AR.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostRecordPaymentAsync(Guid id, decimal amount, string? reference)
    {
        var inv = await db.CustomerInvoices.FirstOrDefaultAsync(i => i.Id == id && i.TenantId == currentUser.TenantId);
        if (inv is null) return NotFound();
        inv.RecordPayment(amount, currentUser.UserId);
        await db.SaveChangesAsync();
        TempData["Success"] = $"Payment of {amount:N2} recorded.";
        return RedirectToPage(new { id });
    }
}
