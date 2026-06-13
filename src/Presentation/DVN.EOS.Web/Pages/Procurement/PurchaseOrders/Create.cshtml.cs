using DVN.EOS.Inventory.Domain;
using DVN.EOS.Procurement.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Procurement.PurchaseOrders;

[Authorize]
public class CreateModel(
    EosDbContext db,
    ICurrentUserService currentUser,
    ISequenceGenerator sequences,
    IAuditService audit) : PageModel
{
    public List<Vendor> Vendors { get; private set; } = [];
    public List<PurchaseRequest> OpenPRs { get; private set; } = [];
    public List<InventoryItem> Items { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var tenantId = currentUser.TenantId;
        Vendors = await db.Vendors
            .Where(v => v.TenantId == tenantId && v.Status != VendorStatus.Blacklisted && v.Status != VendorStatus.Inactive)
            .OrderBy(v => v.LegalName)
            .ToListAsync();
        OpenPRs = await db.PurchaseRequests
            .Where(p => p.TenantId == tenantId && p.Status == PRStatus.Approved)
            .OrderByDescending(p => p.CreatedAt)
            .Take(50)
            .ToListAsync();
        Items = await db.InventoryItems
            .Where(i => i.TenantId == tenantId && i.IsActive)
            .OrderBy(i => i.ItemCode)
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostAsync(
        Guid VendorId, Guid? PRId, string Currency, decimal ExchangeRate,
        string? PaymentTerms, string? DeliveryTerms, string? ExpectedDeliveryDate,
        string? Notes, List<LineInput>? Lines)
    {
        if (VendorId == Guid.Empty)
        {
            TempData["Error"] = "Please select a vendor.";
            await OnGetAsync();
            return Page();
        }

        var tenantId = currentUser.TenantId;
        var by = currentUser.UserId;
        var poNumber = await sequences.NextAsync(tenantId, "POH");

        DateOnly? deliveryDate = string.IsNullOrEmpty(ExpectedDeliveryDate) ? null : DateOnly.Parse(ExpectedDeliveryDate);

        var po = PurchaseOrder.Create(
            tenantId, poNumber, VendorId, PRId == Guid.Empty ? null : PRId,
            string.IsNullOrWhiteSpace(Currency) ? "USD" : Currency,
            ExchangeRate <= 0 ? 1m : ExchangeRate,
            by, PaymentTerms, DeliveryTerms, deliveryDate, Notes?.Trim());

        foreach (var l in Lines ?? [])
        {
            if (l.ItemId == Guid.Empty || string.IsNullOrWhiteSpace(l.Description)) continue;
            var line = PurchaseOrderLine.Create(
                po.Id, l.ItemId, l.Description.Trim(),
                l.OrderedQty, l.WeightGrams, l.WeightCarats, l.UOM ?? "pcs",
                l.UnitCost, l.CostUnit ?? "PerPiece", l.CostCurrency ?? "USD");
            po.AddLine(line);
        }

        db.PurchaseOrders.Add(po);

        // Mark PR as converted if linked
        if (PRId.HasValue && PRId.Value != Guid.Empty)
        {
            var pr = await db.PurchaseRequests.FindAsync(PRId.Value);
            pr?.MarkConverted(by);
        }

        await db.SaveChangesAsync();

        await audit.LogAsync(new AuditEntry(
            tenantId, "PurchaseOrder", po.Id.ToString(), "Created",
            by, HttpContext.Connection.RemoteIpAddress?.ToString(),
            null, new { po.PONumber, VendorId, Currency, TotalValue = po.TotalValue, LineCount = po.Lines.Count }));

        TempData["Success"] = $"Purchase Order {poNumber} created.";
        return RedirectToPage("/Procurement/PurchaseOrders");
    }

    public record LineInput(
        Guid ItemId, string? Description, decimal OrderedQty, decimal WeightGrams,
        decimal WeightCarats, string? UOM, decimal UnitCost,
        string? CostUnit = "PerPiece", string? CostCurrency = "USD");
}
