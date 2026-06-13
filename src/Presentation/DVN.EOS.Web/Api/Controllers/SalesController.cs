using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Sales;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Api.Controllers;

[Route("api/v1/sales")]
public class SalesController(EosDbContext db, SalesNumberService nums) : BaseApiController
{
    // ── Inquiries ────────────────────────────────────────────

    [HttpGet("inquiries")]
    public async Task<IActionResult> GetInquiries(
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var tenantId = TenantId();
        var q = db.SalesInquiries.Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrEmpty(status)) q = q.Where(x => x.Status == status);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.InquiryId)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new {
                x.InquiryId, x.InquiryNo, x.CustomerName, x.CustomerCompany,
                x.Source, x.Status, x.DomainId, x.RequiredByDate, x.CreatedAt,
                SpecCount = x.Specs.Count
            }).ToListAsync();
        return Ok(new { total, page, pageSize, items });
    }

    [HttpGet("inquiries/{id:int}")]
    public async Task<IActionResult> GetInquiry(int id)
    {
        var tenantId = TenantId();
        var inq = await db.SalesInquiries.Include(x => x.Specs)
            .FirstOrDefaultAsync(x => x.InquiryId == id && x.TenantId == tenantId);
        if (inq is null) return ApiNotFound("Inquiry", id);
        return ApiOk(inq);
    }

    [HttpPatch("inquiries/{id:int}/status")]
    public async Task<IActionResult> UpdateInquiryStatus(int id, [FromBody] StatusDto dto)
    {
        var tenantId = TenantId();
        var inq = await db.SalesInquiries.FirstOrDefaultAsync(x => x.InquiryId == id && x.TenantId == tenantId);
        if (inq is null) return ApiNotFound("Inquiry", id);
        inq.Status = dto.Status;
        await db.SaveChangesAsync();
        return ApiOk(new { inq.InquiryId, inq.Status });
    }

    // ── Quotations ───────────────────────────────────────────

    [HttpGet("quotations")]
    public async Task<IActionResult> GetQuotations(
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var tenantId = TenantId();
        var q = db.SalesQuotations.Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrEmpty(status)) q = q.Where(x => x.Status == status);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.QuotationId)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new {
                x.QuotationId, x.QuotationNo, x.CustomerName, x.GradeId,
                x.QuotationDate, x.ValidUntilDate, x.TotalValueUSD, x.Status,
                x.InquiryId, LineCount = x.Lines.Count
            }).ToListAsync();
        return Ok(new { total, page, pageSize, items });
    }

    [HttpGet("quotations/{id:int}")]
    public async Task<IActionResult> GetQuotation(int id)
    {
        var tenantId = TenantId();
        var qt = await db.SalesQuotations.Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.QuotationId == id && x.TenantId == tenantId);
        if (qt is null) return ApiNotFound("Quotation", id);
        return ApiOk(qt);
    }

    [HttpPost("quotations/{id:int}/accept")]
    public async Task<IActionResult> AcceptQuotation(int id)
    {
        var tenantId = TenantId();
        var qt = await db.SalesQuotations.FirstOrDefaultAsync(x => x.QuotationId == id && x.TenantId == tenantId);
        if (qt is null) return ApiNotFound("Quotation", id);
        if (qt.Status != "Sent") return ApiBusinessError("Only Sent quotations can be accepted.");
        qt.Status = "Accepted";
        await db.SaveChangesAsync();
        return ApiOk(new { qt.QuotationId, qt.Status });
    }

    [HttpPost("quotations/{id:int}/reject")]
    public async Task<IActionResult> RejectQuotation(int id, [FromBody] ReasonDto? dto)
    {
        var tenantId = TenantId();
        var qt = await db.SalesQuotations.FirstOrDefaultAsync(x => x.QuotationId == id && x.TenantId == tenantId);
        if (qt is null) return ApiNotFound("Quotation", id);
        qt.Status = "Rejected";
        await db.SaveChangesAsync();
        return ApiOk(new { qt.QuotationId, qt.Status });
    }

    [HttpPost("quotations/{id:int}/send")]
    public async Task<IActionResult> SendQuotation(int id)
    {
        var tenantId = TenantId();
        var qt = await db.SalesQuotations.FirstOrDefaultAsync(x => x.QuotationId == id && x.TenantId == tenantId);
        if (qt is null) return ApiNotFound("Quotation", id);
        if (qt.Status != "Draft") return ApiBusinessError("Only Draft quotations can be sent.");
        qt.Status = "Sent";
        qt.SentAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return ApiOk(new { qt.QuotationId, qt.Status, qt.SentAt });
    }

    // ── Proforma Invoices ────────────────────────────────────

    [HttpGet("proforma-invoices")]
    public async Task<IActionResult> GetPIs(
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var tenantId = TenantId();
        var q = db.SalesProformaInvoices.Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrEmpty(status)) q = q.Where(x => x.Status == status);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.PIId)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new {
                x.PIId, x.PINo, x.CustomerName, x.PIDate, x.ExpiryDate,
                x.TotalPayableUSD, x.AdvanceAmountUSD, x.Status,
                LineCount = x.Lines.Count
            }).ToListAsync();
        return Ok(new { total, page, pageSize, items });
    }

    [HttpGet("proforma-invoices/{id:int}")]
    public async Task<IActionResult> GetPI(int id)
    {
        var tenantId = TenantId();
        var pi = await db.SalesProformaInvoices.Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.PIId == id && x.TenantId == tenantId);
        if (pi is null) return ApiNotFound("Proforma Invoice", id);
        return ApiOk(pi);
    }

    [HttpPost("proforma-invoices/{id:int}/accept")]
    public async Task<IActionResult> AcceptPI(int id)
    {
        var tenantId = TenantId();
        var pi = await db.SalesProformaInvoices.FirstOrDefaultAsync(x => x.PIId == id && x.TenantId == tenantId);
        if (pi is null) return ApiNotFound("Proforma Invoice", id);
        pi.Status = "Accepted";
        await db.SaveChangesAsync();
        return ApiOk(new { pi.PIId, pi.Status });
    }

    [HttpPost("proforma-invoices/{id:int}/cancel")]
    public async Task<IActionResult> CancelPI(int id, [FromBody] ReasonDto? dto)
    {
        var tenantId = TenantId();
        var pi = await db.SalesProformaInvoices.FirstOrDefaultAsync(x => x.PIId == id && x.TenantId == tenantId);
        if (pi is null) return ApiNotFound("Proforma Invoice", id);
        pi.Status = "Cancelled";
        await db.SaveChangesAsync();
        return ApiOk(new { pi.PIId, pi.Status });
    }

    // ── Orders ───────────────────────────────────────────────

    [HttpGet("orders")]
    public async Task<IActionResult> GetOrders(
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var tenantId = TenantId();
        var q = db.DvnOrders.Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrEmpty(status)) q = q.Where(x => x.Status == status);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.DvnOrderId)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new {
                x.DvnOrderId, x.OrderNo, x.CustomerName, x.OrderDate,
                x.RequiredDeliveryDate, x.ConfirmedDeliveryDate, x.TotalValueUSD,
                x.AdvancePaidUSD, x.BalanceDueUSD, x.Status, x.PIId,
                LineCount = x.Lines.Count
            }).ToListAsync();
        return Ok(new { total, page, pageSize, items });
    }

    [HttpGet("orders/{id:int}")]
    public async Task<IActionResult> GetOrder(int id)
    {
        var tenantId = TenantId();
        var order = await db.DvnOrders.Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.DvnOrderId == id && x.TenantId == tenantId);
        if (order is null) return ApiNotFound("Order", id);
        return ApiOk(order);
    }

    [HttpPatch("orders/{id:int}/status")]
    public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] StatusDto dto)
    {
        var tenantId = TenantId();
        var order = await db.DvnOrders.FirstOrDefaultAsync(x => x.DvnOrderId == id && x.TenantId == tenantId);
        if (order is null) return ApiNotFound("Order", id);

        var allowed = new[] { "Confirmed", "InProduction", "QCPass", "ReadyToShip", "Shipped", "Delivered", "Closed", "Cancelled" };
        if (!allowed.Contains(dto.Status)) return ApiBusinessError($"Invalid order status '{dto.Status}'.");

        order.Status = dto.Status;
        if (dto.Status == "Delivered") order.ActualDeliveryDate = DateOnly.FromDateTime(DateTime.UtcNow);
        await db.SaveChangesAsync();
        return ApiOk(new { order.DvnOrderId, order.Status });
    }

    [HttpPatch("orders/{orderId:int}/lines/{lineId:int}/production-status")]
    public async Task<IActionResult> UpdateLineProductionStatus(int orderId, int lineId, [FromBody] StatusDto dto)
    {
        var tenantId = TenantId();
        var order = await db.DvnOrders.AnyAsync(x => x.DvnOrderId == orderId && x.TenantId == tenantId);
        if (!order) return ApiNotFound("Order", orderId);
        var line = await db.DvnOrderLines.FirstOrDefaultAsync(x => x.OrderLineId == lineId && x.DvnOrderId == orderId);
        if (line is null) return ApiNotFound("OrderLine", lineId);
        line.ProductionStatus = dto.Status;
        await db.SaveChangesAsync();
        return ApiOk(new { line.OrderLineId, line.ProductionStatus });
    }

    // ── Design SKU lookup (for inquiry/quotation create) ─────

    [HttpGet("design-lookup/{sku}")]
    public async Task<IActionResult> DesignLookup(string sku)
    {
        var design = await db.DesignMasters
            .Where(d => d.SKUNumber == sku && d.Status == 5)
            .Select(d => new {
                d.Id, d.SKUNumber, d.Title, d.CategoryId, d.CategoryName,
                d.WaxWeight, d.Status
            }).FirstOrDefaultAsync();
        if (design is null) return ApiNotFound("Design", sku);
        return ApiOk(design);
    }

    // ── Helpers ──────────────────────────────────────────────

    private Guid TenantId()
    {
        var claim = User.FindFirst("tenant_id")?.Value;
        return claim is not null ? Guid.Parse(claim) : Guid.Empty;
    }

    public record StatusDto(string Status);
    public record ReasonDto(string? Reason);
}
