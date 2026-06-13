using DVN.EOS.Commercial.Application.Commands;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Commercial.Complaints;

[Authorize]
public class CreateComplaintModel(IMediator mediator, EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    [BindProperty] public string CustomerCode { get; set; } = "";
    [BindProperty] public string? SalesOrderNumber { get; set; }
    [BindProperty] public string ComplaintType { get; set; } = "Quality";
    [BindProperty] public string Source { get; set; } = "Internal";
    [BindProperty] public string Description { get; set; } = "";

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(CustomerCode) || string.IsNullOrWhiteSpace(Description))
        {
            TempData["Error"] = "Customer Code and Description are required.";
            return Page();
        }

        var customer = await db.Customers.FirstOrDefaultAsync(c =>
            c.TenantId == currentUser.TenantId &&
            c.CustomerCode == CustomerCode.Trim().ToUpperInvariant() &&
            !c.IsDeleted);

        if (customer is null)
        {
            TempData["Error"] = $"Customer '{CustomerCode}' not found.";
            return Page();
        }

        Guid? orderId = null;
        if (!string.IsNullOrWhiteSpace(SalesOrderNumber))
        {
            var order = await db.SalesOrders.FirstOrDefaultAsync(o =>
                o.TenantId == currentUser.TenantId &&
                o.OrderNumber == SalesOrderNumber.Trim().ToUpperInvariant() && !o.IsDeleted);
            orderId = order?.Id;
        }

        var result = await mediator.Send(new DVN.EOS.Web.Api.Controllers.CreateComplaintRequest(
            customer.Id, orderId, ComplaintType, Description, Source));

        // Use API directly since we don't have a MediatR command for complaints
        var sequences = HttpContext.RequestServices.GetRequiredService<ISequenceGenerator>();
        var number = await sequences.NextAsync(currentUser.TenantId, "CMP");
        var complaint = DVN.EOS.CustomerRelations.Domain.Complaint.Create(
            currentUser.TenantId, number, customer.Id, orderId, Source, ComplaintType, Description, currentUser.UserId);
        db.Complaints.Add(complaint);
        await db.SaveChangesAsync();

        TempData["Success"] = $"Complaint {number} registered. Account manager has been notified.";
        return RedirectToPage("/Commercial/Complaints/Index");
    }
}
