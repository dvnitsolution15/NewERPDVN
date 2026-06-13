using DVN.EOS.Finance.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Finance;

[Authorize]
public class GoldLoansModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<GoldLoan> Loans { get; private set; } = new();
    public decimal TotalOutstandingGrams { get; private set; }
    public int ActiveCount { get; private set; }
    public decimal InterestPaidMTD { get; private set; }

    public async Task OnGetAsync()
    {
        Loans = await db.GoldLoans
            .Where(l => l.TenantId == currentUser.TenantId)
            .OrderByDescending(l => l.LoanDate)
            .ToListAsync();

        ActiveCount = Loans.Count(l => l.Status == "Active" || l.Status == "PartiallyRepaid");
        TotalOutstandingGrams = Loans.Where(l => l.Status != "Closed")
            .Sum(l => l.OutstandingWeightGrams);
        InterestPaidMTD = Loans.Sum(l => l.InterestPaid);
    }
}
