using DVN.EOS.Commercial.Application;
using DVN.EOS.Commercial.Application.Commands;
using DVN.EOS.Commercial.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DVN.EOS.Web.Pages.Commercial;

[Authorize]
public class OrderDetailModel(
    ISalesOrderRepository orderRepo,
    IMediator mediator,
    ICurrentUserService currentUser) : PageModel
{
    public SalesOrderDetailDto? Order { get; private set; }

    public async Task OnGetAsync(Guid id)
    {
        Order = await orderRepo.GetDetailAsync(id, currentUser.TenantId);
    }

    public async Task<IActionResult> OnPostConfirmAsync(Guid orderId, DateOnly deliveryDate)
    {
        var result = await mediator.Send(new ConfirmSalesOrderCommand(orderId, deliveryDate, null));
        if (result.IsSuccess)
            return RedirectToPage(new { id = orderId });

        TempData["Error"] = result.Error;
        Order = await orderRepo.GetDetailAsync(orderId, currentUser.TenantId);
        return Page();
    }
}
