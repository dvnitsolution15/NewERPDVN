using DVN.EOS.Commercial.Application.Commands;
using DVN.EOS.SharedKernel.Application;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.Portal;

[Authorize]
public class NewRFQModel(IMediator mediator, ICurrentUserService currentUser) : PageModel
{
    [BindProperty] public string Title { get; set; } = "";
    [BindProperty] public string? Description { get; set; }
    [BindProperty] public int? QuantityRequired { get; set; }
    [BindProperty] public string? MetalType { get; set; }
    [BindProperty] public decimal? Karat { get; set; }
    [BindProperty] public string? FinishType { get; set; }
    [BindProperty] public string? StoneSpec { get; set; }
    [BindProperty] public decimal? WeightPerPieceGrams { get; set; }
    [BindProperty] public decimal? TargetPriceMin { get; set; }
    [BindProperty] public decimal? TargetPriceMax { get; set; }
    [BindProperty] public string TargetCurrency { get; set; } = "USD";
    [BindProperty] public DateOnly? RequiredByDate { get; set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            TempData["Error"] = "Please enter a product title.";
            return Page();
        }

        var description = string.IsNullOrWhiteSpace(Description) ? null : Description;
        if (!string.IsNullOrWhiteSpace(StoneSpec))
            description = $"{description}\n\nStone Spec: {StoneSpec}";
        if (WeightPerPieceGrams.HasValue && WeightPerPieceGrams > 0)
        {
            var wax = Math.Round(WeightPerPieceGrams.Value * 0.089m, 4);
            description = $"{description}\n\nWeightGrams:{WeightPerPieceGrams:F3} WaxWeight:{wax:F4}";
        }

        var result = await mediator.Send(new CreateRFQCommand(
            Title: Title,
            Description: description,
            CustomerId: null,
            ProspectName: null,
            Source: "CustomerPortal",
            ProductCategory: MetalType,
            QuantityRequired: QuantityRequired,
            TargetPrice: TargetPriceMin,
            TargetCurrency: TargetCurrency,
            RequiredByDate: RequiredByDate));

        if (result.IsSuccess)
        {
            TempData["Success"] = $"RFQ '{result.Value.RFQNumber}' submitted successfully. Our team will respond within 2–4 business hours.";
            return RedirectToPage("/Portal/RFQs");
        }

        TempData["Error"] = result.Error;
        return Page();
    }
}
