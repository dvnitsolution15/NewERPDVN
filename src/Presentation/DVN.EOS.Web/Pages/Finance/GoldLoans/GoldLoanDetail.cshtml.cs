using DVN.EOS.Finance.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace DVN.EOS.Web.Pages.Finance.GoldLoans;
[Authorize]
public class GoldLoanDetailModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public GoldLoan? Loan { get; private set; }
    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        Loan = await db.GoldLoans.FirstOrDefaultAsync(l => l.Id == id && l.TenantId == currentUser.TenantId);
        return Loan is null ? NotFound() : Page();
    }
    public async Task<IActionResult> OnPostRepayAsync(Guid id, decimal weightGrams, decimal interest)
    {
        var loan = await db.GoldLoans.FirstOrDefaultAsync(l => l.Id == id && l.TenantId == currentUser.TenantId);
        if (loan is null) return NotFound();
        loan.RecordRepayment(weightGrams, interest, currentUser.UserId);
        await db.SaveChangesAsync();
        TempData["Success"] = $"Repayment of {weightGrams:F4}g recorded.";
        return RedirectToPage(new { id });
    }
}