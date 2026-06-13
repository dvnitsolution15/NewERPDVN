using DVN.EOS.Commercial.Application;
using DVN.EOS.Commercial.Application.Commands;
using DVN.EOS.Commercial.Application.DTOs;
using DVN.EOS.Commercial.Domain;
using DVN.EOS.SharedKernel.Application;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.Commercial.Quotations;

[Authorize]
public class IndexModel(IQuotationRepository quotationRepo, IMediator mediator, ICurrentUserService currentUser) : PageModel
{
    public List<QuotationDto> Quotations { get; private set; } = new();
    public int TotalCount { get; private set; }
    [Microsoft.AspNetCore.Mvc.FromQuery] public string? Status { get; set; }

    public async Task OnGetAsync()
    {
        var result = await quotationRepo.GetQuotationsAsync(currentUser.TenantId, 1, 50, Status);
        Quotations = result.Items.ToList();
        TotalCount = result.TotalRecords;
    }

    public async Task<IActionResult> OnPostGeneratePIAsync(Guid quotationId)
    {
        var result = await mediator.Send(new GenerateProformaInvoiceCommand(
            quotationId, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)), null, null, null, null));

        TempData[result.IsSuccess ? "Success" : "Error"] =
            result.IsSuccess ? $"Proforma Invoice {result.Value.PINumber} generated." : result.Error;
        return RedirectToPage();
    }
}
