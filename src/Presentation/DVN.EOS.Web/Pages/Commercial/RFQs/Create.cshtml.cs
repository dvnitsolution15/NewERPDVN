using DVN.EOS.Commercial.Application.Commands;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Commercial.RFQs;

[Authorize]
public class CreateModel(IMediator mediator, ICurrentUserService currentUser, EosDbContext db) : PageModel
{
    [BindProperty] public string Title { get; set; } = "";
    [BindProperty] public string Source { get; set; } = "Manual";
    [BindProperty] public string? CustomerCode { get; set; }
    [BindProperty] public string? ProspectName { get; set; }
    [BindProperty] public string? ProductCategory { get; set; }
    [BindProperty] public int? QuantityRequired { get; set; }
    [BindProperty] public decimal? TargetPrice { get; set; }
    [BindProperty] public string TargetCurrency { get; set; } = "USD";
    [BindProperty] public DateOnly? RequiredByDate { get; set; }
    [BindProperty] public string? Description { get; set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            TempData["Error"] = "Title is required.";
            return Page();
        }

        // Resolve customer if code provided
        Guid? customerId = null;
        if (!string.IsNullOrWhiteSpace(CustomerCode))
        {
            var customer = await db.Customers.FirstOrDefaultAsync(c =>
                c.TenantId == currentUser.TenantId &&
                c.CustomerCode == CustomerCode.Trim().ToUpperInvariant() &&
                !c.IsDeleted);

            if (customer is null)
            {
                TempData["Error"] = $"Customer code '{CustomerCode}' not found. Leave blank to use Prospect Name.";
                return Page();
            }
            customerId = customer.Id;
        }

        var result = await mediator.Send(new CreateRFQCommand(
            Title: Title.Trim(),
            Description: Description,
            CustomerId: customerId,
            ProspectName: string.IsNullOrWhiteSpace(ProspectName) ? null : ProspectName.Trim(),
            Source: Source,
            ProductCategory: ProductCategory,
            QuantityRequired: QuantityRequired,
            TargetPrice: TargetPrice,
            TargetCurrency: TargetCurrency,
            RequiredByDate: RequiredByDate));

        if (result.IsSuccess)
        {
            TempData["Success"] = $"RFQ {result.Value.RFQNumber} created successfully.";
            return RedirectToPage("/Commercial/RFQs");
        }

        TempData["Error"] = result.Error;
        return Page();
    }
}
