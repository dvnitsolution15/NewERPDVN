using DVN.EOS.Commercial.Application;
using DVN.EOS.Commercial.Application.DTOs;
using DVN.EOS.CustomerRelations.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Commercial.Customers;

[Authorize]
public class CustomerDetailModel(
    EosDbContext db,
    ISalesOrderRepository orderRepo,
    IRFQRepository rfqRepo,
    ICurrentUserService currentUser) : PageModel
{
    public Customer? Customer { get; private set; }
    public int OrderCount { get; private set; }
    public decimal TotalRevenue { get; private set; }
    public int OpenComplaintCount { get; private set; }
    public List<SalesOrderDto> RecentOrders { get; private set; } = new();
    public List<RFQListItemDto> RecentRFQs { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        Customer = await db.Customers.FirstOrDefaultAsync(c =>
            c.Id == id && c.TenantId == currentUser.TenantId && !c.IsDeleted);
        if (Customer is null) return NotFound();
        await LoadStats(id);
        return Page();
    }

    public async Task<IActionResult> OnPostEditAsync(Guid id, string legalName, string? tradeName,
        string tier, string? country, string currencyCode, string? paymentTerms, string? taxId, string? notes)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == currentUser.TenantId);
        if (customer is null) return NotFound();

        if (!Enum.TryParse<CustomerTier>(tier, out var customerTier)) customerTier = CustomerTier.Bronze;
        customer.ChangeTier(customerTier, currentUser.UserId);

        await db.SaveChangesAsync();
        TempData["Success"] = $"Customer {customer.CustomerCode} updated.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostPlaceCreditHoldAsync(Guid id)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == currentUser.TenantId);
        if (customer is null) return NotFound();
        customer.PlaceCreditHold("Manual hold by " + currentUser.FullName, currentUser.UserId);
        await db.SaveChangesAsync();
        TempData["Success"] = "Customer placed on credit hold.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostReleaseCreditHoldAsync(Guid id)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == currentUser.TenantId);
        if (customer is null) return NotFound();
        customer.ReleaseCreditHold(currentUser.UserId);
        await db.SaveChangesAsync();
        TempData["Success"] = "Credit hold released.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostSetCreditAsync(Guid id, decimal limit)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == currentUser.TenantId);
        if (customer is null) return NotFound();
        customer.SetCreditLimit(limit, currentUser.UserId);
        await db.SaveChangesAsync();
        TempData["Success"] = $"Credit limit set to {limit:N2}.";
        return RedirectToPage(new { id });
    }

    private async Task LoadStats(Guid customerId)
    {
        var orders = await orderRepo.GetOrdersAsync(currentUser.TenantId, 1, 5, null, null, customerId, null);
        RecentOrders = orders.Items.ToList();
        OrderCount = orders.TotalRecords;
        TotalRevenue = await db.SalesOrders
            .Where(o => o.TenantId == currentUser.TenantId && o.CustomerId == customerId && !o.IsDeleted)
            .SumAsync(o => (decimal?)o.TotalValue) ?? 0;

        var rfqs = await rfqRepo.GetRFQsAsync(currentUser.TenantId, 1, 5, null, null, null, customerId);
        RecentRFQs = rfqs.Items.ToList();

        OpenComplaintCount = await db.Complaints.CountAsync(c =>
            c.TenantId == currentUser.TenantId &&
            c.CustomerId == customerId &&
            c.Status != ComplaintStatus.ClosedResolved &&
            c.Status != ComplaintStatus.ClosedNoAction &&
            !c.IsDeleted);
    }
}
