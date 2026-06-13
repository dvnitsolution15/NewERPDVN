using DVN.EOS.MES.Application;
using DVN.EOS.MES.Application.Commands;
using DVN.EOS.MES.Application.DTOs;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace DVN.EOS.Web.Pages.MES.Orders;

[Authorize]
public class CreateModel(
    IMediator mediator,
    IRoutingRepository routingRepo,
    ICurrentUserService currentUser,
    EosDbContext db) : PageModel
{
    [BindProperty] public string DvnOrderNo { get; set; } = "";
    [BindProperty] public string DesignCode { get; set; } = "";
    [BindProperty] public int Quantity { get; set; } = 1;
    [BindProperty] public string Priority { get; set; } = "Normal";
    [BindProperty] public decimal EstimatedCost { get; set; } = 0;
    [BindProperty] public DateOnly? TargetStartDate { get; set; }
    [BindProperty] public DateOnly? TargetEndDate { get; set; }
    [BindProperty] public Guid? RoutingId { get; set; }
    [BindProperty] public string? Notes { get; set; }

    public List<RoutingTemplateDto> AvailableRoutings { get; private set; } = new();
    public List<(string OrderNo, string Display)> AvailableSalesOrders { get; private set; } = new();
    public string OrderLinesJson { get; private set; } = "{}";

    public async Task OnGetAsync()
    {
        await LoadPickerDataAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(DvnOrderNo) || string.IsNullOrWhiteSpace(DesignCode))
        {
            TempData["Error"] = "DVN Order No and Design Code are required.";
            await LoadPickerDataAsync();
            return Page();
        }

        var tenantGuid = currentUser.TenantId.Value;

        var dvnOrder = await db.DvnOrders
            .FirstOrDefaultAsync(o => o.TenantId == tenantGuid && o.OrderNo == DvnOrderNo.Trim());
        if (dvnOrder is null)
        {
            TempData["Error"] = $"DVN Order '{DvnOrderNo}' not found.";
            await LoadPickerDataAsync();
            return Page();
        }

        var design = await db.DesignMasters
            .FirstOrDefaultAsync(d => d.TenantId == currentUser.TenantId &&
                                      d.SKUNumber == DesignCode.Trim().ToUpperInvariant() &&
                                      !d.IsDeleted);
        if (design is null)
        {
            TempData["Error"] = $"Design '{DesignCode}' not found or not active.";
            await LoadPickerDataAsync();
            return Page();
        }

        var routingId = RoutingId;
        if (!routingId.HasValue)
        {
            var defaultRouting = await routingRepo.GetCurrentForCategoryAsync(design.CategoryName, currentUser.TenantId);
            if (defaultRouting is null)
            {
                TempData["Error"] = $"No active routing template for category '{design.CategoryName}'. " +
                    "Go to Production > Routings to create one first.";
                await LoadPickerDataAsync();
                return Page();
            }
            routingId = defaultRouting.Id;
        }

        var salesOrderGuid = new Guid(dvnOrder.DvnOrderId, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

        var result = await mediator.Send(new CreateProductionOrderCommand(
            SalesOrderId: salesOrderGuid,
            SalesOrderLineId: null,
            DesignId: design.Id,
            BOMId: null,
            MoldId: null,
            RoutingId: routingId.Value,
            BatchId: null,
            Quantity: Quantity,
            TargetStartDate: TargetStartDate,
            TargetEndDate: TargetEndDate,
            Priority: Priority,
            EstimatedCost: EstimatedCost));

        if (result.IsSuccess)
        {
            TempData["Success"] = $"Production Order {result.Value.PONumber} created for {dvnOrder.OrderNo}.";
            return RedirectToPage("/MES/Board");
        }

        TempData["Error"] = result.Error;
        await LoadPickerDataAsync();
        return Page();
    }

    private async Task LoadPickerDataAsync()
    {
        var routingsResult = await routingRepo.GetRoutingsAsync(currentUser.TenantId, 1, 50);
        AvailableRoutings = routingsResult.Items.ToList();

        var orders = await db.DvnOrders
            .Include(o => o.Lines)
            .Where(o => o.TenantId == currentUser.TenantId.Value && o.Status != "Cancelled")
            .OrderByDescending(o => o.DvnOrderId)
            .Take(200)
            .ToListAsync();

        AvailableSalesOrders = orders
            .Select(o => (o.OrderNo, $"{o.OrderNo} — {o.CustomerName} ({o.OrderDate:dd-MMM-yy})"))
            .ToList();

        var linesDict = orders.ToDictionary(
            o => o.OrderNo,
            o => o.Lines.OrderBy(l => l.Sequence).Select(l => new
            {
                sku = l.DesignSKU,
                display = string.IsNullOrWhiteSpace(l.Description)
                    ? $"{l.DesignSKU} ({l.Quantity} pcs)"
                    : $"{l.DesignSKU} — {l.Description} ({l.Quantity} pcs)",
                qty = l.Quantity
            }).ToList());

        OrderLinesJson = JsonSerializer.Serialize(linesDict);
    }
}
