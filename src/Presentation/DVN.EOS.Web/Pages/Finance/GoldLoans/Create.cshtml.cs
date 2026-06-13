using DVN.EOS.Finance.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.Finance.GoldLoans;

[Authorize]
public class CreateModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    [BindProperty] public string LoanReference { get; set; } = "";
    [BindProperty] public string LenderName { get; set; } = "";
    [BindProperty] public string MetalType { get; set; } = "Gold";
    [BindProperty] public decimal Karat { get; set; } = 750;
    [BindProperty] public decimal WeightBorrowedGrams { get; set; }
    [BindProperty] public DateOnly LoanDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    [BindProperty] public decimal InterestRatePct { get; set; } = 0;

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(LoanReference) || string.IsNullOrWhiteSpace(LenderName) || WeightBorrowedGrams <= 0)
        {
            TempData["Error"] = "Loan Reference, Lender Name, and Weight are required.";
            return Page();
        }

        var loan = GoldLoan.Create(
            currentUser.TenantId, LoanReference.Trim(), LenderName.Trim(),
            MetalType, Karat, WeightBorrowedGrams, LoanDate, InterestRatePct, currentUser.UserId);

        db.GoldLoans.Add(loan);
        await db.SaveChangesAsync();

        TempData["Success"] = $"Gold Loan {LoanReference} recorded. {WeightBorrowedGrams:F4}g of {MetalType} borrowed from {LenderName}.";
        return RedirectToPage("/Finance/GoldLoans");
    }
}
