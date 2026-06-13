using DVN.EOS.Procurement.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Api.Controllers;

[Route("api/v1/procurement")]
public class ProcurementController(
    EosDbContext db,
    ICurrentUserService currentUser,
    ISequenceGenerator sequences) : BaseApiController
{
    // ── Vendors ───────────────────────────────────────────────
    [HttpGet("vendors")]
    [RequirePermission(PermissionCodes.Commercial.RFQView)]
    public async Task<IActionResult> GetVendors(
        [FromQuery] string? search = null, [FromQuery] string? category = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
    {
        var q = db.Vendors.Where(v => v.TenantId == currentUser.TenantId && !v.IsDeleted);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(v => v.LegalName.Contains(search) || v.VendorCode.Contains(search));
        if (!string.IsNullOrWhiteSpace(category))
            q = q.Where(v => v.Category == category);

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(v => v.LegalName).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(v => new { v.Id, v.VendorCode, v.LegalName, v.Category, v.Country, v.CurrencyCode, v.QualityScore, v.DeliveryScore, v.OverallRating, v.Status, v.NDASigned })
            .ToListAsync(ct);

        return PagedOk(new PagedResult<object>(items.Cast<object>().ToList(), page, pageSize, total));
    }

    [HttpGet("vendors/{id:guid}")]
    [RequirePermission(PermissionCodes.Commercial.RFQView)]
    public async Task<IActionResult> GetVendor(Guid id, CancellationToken ct = default)
    {
        var v = await db.Vendors.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId && !x.IsDeleted, ct);
        if (v is null) return ApiNotFound("Vendor", id);
        return ApiOk(new { v.Id, v.VendorCode, v.LegalName, v.TradeName, v.Category, v.Country, v.CurrencyCode, v.PaymentTerms, v.CreditLimit, v.TaxId, v.NDASigned, v.NDAExpiryDate, v.QualityScore, v.DeliveryScore, v.PriceScore, v.OverallRating, v.Status, v.CreatedAt });
    }

    [HttpPost("vendors")]
    [RequirePermission(PermissionCodes.Commercial.RFQCreate)]
    public async Task<IActionResult> CreateVendor([FromBody] CreateVendorRequest req, CancellationToken ct = default)
    {
        var code = await sequences.NextAsync(currentUser.TenantId, "VND", ct);
        var vendor = Vendor.Create(currentUser.TenantId, code, req.LegalName, req.Category, currentUser.UserId);
        db.Vendors.Add(vendor);
        await db.SaveChangesAsync(ct);
        return ApiCreated(new { vendor.Id, vendor.VendorCode, vendor.LegalName });
    }

    [HttpPost("vendors/{id:guid}/activate")]
    [RequirePermission(PermissionCodes.Commercial.RFQCreate)]
    public async Task<IActionResult> ActivateVendor(Guid id, CancellationToken ct = default)
    {
        var v = await db.Vendors.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId, ct);
        if (v is null) return ApiNotFound("Vendor", id);
        v.Activate(currentUser.UserId);
        await db.SaveChangesAsync(ct);
        return ApiNoContent();
    }

    [HttpPost("vendors/{id:guid}/blacklist")]
    [RequirePermission(PermissionCodes.Commercial.RFQMarkLost)]
    public async Task<IActionResult> BlacklistVendor(Guid id, CancellationToken ct = default)
    {
        var v = await db.Vendors.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId, ct);
        if (v is null) return ApiNotFound("Vendor", id);
        try { v.Blacklist(currentUser.UserId); }
        catch (InvalidOperationException ex) { return ApiConflict(ex.Message); }
        await db.SaveChangesAsync(ct);
        return ApiNoContent();
    }

    // ── Inventory ─────────────────────────────────────────────
    [HttpGet("inventory/items")]
    [RequirePermission(PermissionCodes.Inventory.ItemsView)]
    public async Task<IActionResult> GetInventoryItems(
        [FromQuery] string? search = null, [FromQuery] string? category = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
    {
        var q = db.InventoryItems.Where(i => i.TenantId == currentUser.TenantId && !i.IsDeleted);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(i => i.ItemName.Contains(search) || i.ItemCode.Contains(search));
        if (!string.IsNullOrWhiteSpace(category))
            q = q.Where(i => i.Category == category);

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(i => i.ItemCode).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(i => new { i.Id, i.ItemCode, i.ItemName, i.Category, i.SubCategory, i.UOM, i.TrackingType, i.ReorderPoint, i.ReorderQuantity, i.IsActive })
            .ToListAsync(ct);

        return PagedOk(new PagedResult<object>(items.Cast<object>().ToList(), page, pageSize, total));
    }

    [HttpGet("inventory/stock-balances")]
    [RequirePermission(PermissionCodes.Inventory.LedgerView)]
    public async Task<IActionResult> GetStockBalances(CancellationToken ct = default)
    {
        var balances = await db.StockBalances
            .Where(b => b.TenantId == currentUser.TenantId)
            .Join(db.InventoryItems, b => b.ItemId, i => i.Id, (b, i) => new
            {
                b.ItemId,
                i.ItemCode,
                i.ItemName,
                i.Category,
                i.UOM,
                b.CurrentQty,
                b.CurrentWeightGrams,
                b.AverageCost,
                b.LastUpdatedAt,
                IsbelowReorder = b.CurrentQty <= i.ReorderPoint
            })
            .OrderBy(b => b.ItemCode)
            .ToListAsync(ct);

        return ApiOk(balances);
    }

    [HttpGet("inventory/alerts/reorder")]
    [RequirePermission(PermissionCodes.Inventory.AlertsView)]
    public async Task<IActionResult> GetReorderAlerts(CancellationToken ct = default)
    {
        var alerts = await db.InventoryItems
            .Where(i => i.TenantId == currentUser.TenantId && i.IsActive && !i.IsDeleted)
            .Where(i => db.StockBalances
                .Where(b => b.ItemId == i.Id && b.TenantId == currentUser.TenantId)
                .Sum(b => (decimal?)b.CurrentQty) <= i.ReorderPoint)
            .Select(i => new { i.Id, i.ItemCode, i.ItemName, i.Category, i.ReorderPoint, i.ReorderQuantity, i.UOM, i.PreferredVendorId })
            .ToListAsync(ct);

        return ApiOk(alerts);
    }
}

public record CreateVendorRequest(string LegalName, string? TradeName, string? Category, string? Country, string? CurrencyCode);
