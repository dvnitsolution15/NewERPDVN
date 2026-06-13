using DVN.EOS.Commercial.Application;
using DVN.EOS.Commercial.Application.Commands;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.Web.Infrastructure.Services;
using DVN.EOS.Web.Middleware;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DVN.EOS.Web.Api.Controllers;

[Route("api/v1/commercial")]
public class CommercialController(IMediator mediator, IRFQRepository rfqRepo,
    IQuotationRepository quotationRepo, ISalesOrderRepository orderRepo,
    IProformaInvoiceRepository piRepo,
    CommercialPdfService pdfService,
    DVN.EOS.SharedKernel.Application.ICurrentUserService currentUser) : BaseApiController
{
    // ── RFQs ─────────────────────────────────────────────────
    [HttpGet("rfqs")]
    [RequirePermission(PermissionCodes.Commercial.RFQView)]
    public async Task<IActionResult> GetRFQs(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null, [FromQuery] string? status = null,
        [FromQuery] Guid? assignedTo = null, [FromQuery] Guid? customerId = null,
        CancellationToken ct = default)
    {
        var result = await rfqRepo.GetRFQsAsync(currentUser.TenantId, page, pageSize,
            search, status, assignedTo, customerId, ct);
        return PagedOk(result);
    }

    [HttpGet("rfqs/{id:guid}")]
    [RequirePermission(PermissionCodes.Commercial.RFQView)]
    public async Task<IActionResult> GetRFQ(Guid id, CancellationToken ct = default)
    {
        var result = await rfqRepo.GetDetailAsync(id, currentUser.TenantId, ct);
        return result is not null ? ApiOk(result) : ApiNotFound("RFQ", id);
    }

    [HttpPost("rfqs")]
    [RequirePermission(PermissionCodes.Commercial.RFQCreate)]
    public async Task<IActionResult> CreateRFQ([FromBody] CreateRFQCommand cmd, CancellationToken ct = default)
    {
        var result = await mediator.Send(cmd, ct);
        return result.IsSuccess ? ApiCreated(result.Value) : FromResult(result);
    }

    [HttpPost("rfqs/{id:guid}/assign")]
    [RequirePermission(PermissionCodes.Commercial.RFQAssign)]
    public async Task<IActionResult> AssignRFQ(Guid id, [FromBody] AssignRequest body, CancellationToken ct = default)
    {
        var result = await mediator.Send(new AssignRFQCommand(id, body.AssignedTo), ct);
        return result.IsSuccess ? ApiNoContent() : FromResult(result);
    }

    [HttpPost("rfqs/{id:guid}/mark-lost")]
    [RequirePermission(PermissionCodes.Commercial.RFQMarkLost)]
    public async Task<IActionResult> MarkRFQLost(Guid id, [FromBody] RejectRequest body, CancellationToken ct = default)
    {
        var result = await mediator.Send(new MarkRFQLostCommand(id, body.Reason), ct);
        return result.IsSuccess ? ApiNoContent() : FromResult(result);
    }

    [HttpPost("rfqs/{id:guid}/negotiation-rounds")]
    [RequirePermission(PermissionCodes.Commercial.RFQCreate)]
    public async Task<IActionResult> RecordNegotiation(Guid id, [FromBody] RecordNegotiationCommand cmd, CancellationToken ct = default)
    {
        var result = await mediator.Send(cmd with { RFQId = id }, ct);
        return result.IsSuccess ? ApiNoContent() : FromResult(result);
    }

    // ── Quotations ───────────────────────────────────────────
    [HttpGet("quotations")]
    [RequirePermission(PermissionCodes.Commercial.QuotationsView)]
    public async Task<IActionResult> GetQuotations(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        [FromQuery] string? status = null, CancellationToken ct = default)
    {
        var result = await quotationRepo.GetQuotationsAsync(currentUser.TenantId, page, pageSize, status, ct);
        return PagedOk(result);
    }

    [HttpPost("rfqs/{rfqId:guid}/quotation/generate")]
    [RequirePermission(PermissionCodes.Commercial.QuotationsGenerate)]
    public async Task<IActionResult> GenerateQuotation(Guid rfqId, [FromBody] GenerateQuotationCommand cmd, CancellationToken ct = default)
    {
        var result = await mediator.Send(cmd with { RFQId = rfqId }, ct);
        return result.IsSuccess ? ApiCreated(result.Value) : FromResult(result);
    }

    // ── Proforma Invoices ────────────────────────────────────
    [HttpGet("proforma-invoices")]
    [RequirePermission(PermissionCodes.Commercial.PIView)]
    public async Task<IActionResult> GetPIs(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        [FromQuery] string? status = null, CancellationToken ct = default)
    {
        var result = await piRepo.GetPIsAsync(currentUser.TenantId, page, pageSize, status, ct);
        return PagedOk(result);
    }

    [HttpPost("quotations/{quotationId:guid}/proforma-invoice/generate")]
    [RequirePermission(PermissionCodes.Commercial.PIGenerate)]
    public async Task<IActionResult> GeneratePI(Guid quotationId, [FromBody] GenerateProformaInvoiceCommand cmd, CancellationToken ct = default)
    {
        var result = await mediator.Send(cmd with { QuotationId = quotationId }, ct);
        return result.IsSuccess ? ApiCreated(result.Value) : FromResult(result);
    }

    [HttpPost("proforma-invoices/{id:guid}/mark-accepted")]
    [RequirePermission(PermissionCodes.Commercial.PIGenerate)]
    public async Task<IActionResult> AcceptPI(Guid id, CancellationToken ct = default)
    {
        var result = await mediator.Send(new AcceptProformaInvoiceCommand(id), ct);
        return result.IsSuccess ? ApiNoContent() : FromResult(result);
    }

    // ── Sales Orders ─────────────────────────────────────────
    [HttpGet("orders")]
    [RequirePermission(PermissionCodes.Commercial.OrdersView)]
    public async Task<IActionResult> GetOrders(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null, [FromQuery] string? status = null,
        [FromQuery] Guid? customerId = null, [FromQuery] string? sortBy = null,
        CancellationToken ct = default)
    {
        var result = await orderRepo.GetOrdersAsync(currentUser.TenantId, page, pageSize,
            search, status, customerId, sortBy, ct);
        return PagedOk(result);
    }

    [HttpGet("orders/{id:guid}")]
    [RequirePermission(PermissionCodes.Commercial.OrdersView)]
    public async Task<IActionResult> GetOrderDetail(Guid id, CancellationToken ct = default)
    {
        var result = await orderRepo.GetDetailAsync(id, currentUser.TenantId, ct);
        return result is not null ? ApiOk(result) : ApiNotFound("SalesOrder", id);
    }

    [HttpPost("proforma-invoices/{piId:guid}/order")]
    [RequirePermission(PermissionCodes.Commercial.OrdersConfirm)]
    public async Task<IActionResult> CreateOrder(Guid piId, [FromBody] CreateSalesOrderCommand cmd, CancellationToken ct = default)
    {
        var result = await mediator.Send(cmd with { PIId = piId }, ct);
        return result.IsSuccess ? ApiCreated(result.Value) : FromResult(result);
    }

    [HttpPost("orders/{id:guid}/confirm")]
    [RequirePermission(PermissionCodes.Commercial.OrdersConfirm)]
    public async Task<IActionResult> ConfirmOrder(Guid id, [FromBody] ConfirmOrderRequest body, CancellationToken ct = default)
    {
        var result = await mediator.Send(new ConfirmSalesOrderCommand(id, body.ConfirmedDeliveryDate, body.ConfirmationDocumentId), ct);
        return result.IsSuccess ? ApiOk(result.Value) : FromResult(result);
    }

    [HttpPost("orders/{id:guid}/cancel")]
    [RequirePermission(PermissionCodes.Commercial.OrdersCancel)]
    public async Task<IActionResult> CancelOrder(Guid id, [FromBody] RejectRequest body, CancellationToken ct = default)
    {
        var result = await mediator.Send(new CancelSalesOrderCommand(id, body.Reason), ct);
        return result.IsSuccess ? ApiNoContent() : FromResult(result);
    }

    // ── PDF Downloads ────────────────────────────────────────
    [HttpGet("quotations/{id:guid}/pdf")]
    [RequirePermission(PermissionCodes.Commercial.QuotationsView)]
    public async Task<IActionResult> QuotationPdf(Guid id, CancellationToken ct = default)
    {
        try
        {
            var pdf = await pdfService.QuotationPdfAsync(id, currentUser.TenantId, ct);
            return File(pdf, "application/pdf", $"Quotation-{id:N}.pdf");
        }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
    }

    [HttpGet("proforma-invoices/{id:guid}/pdf")]
    [RequirePermission(PermissionCodes.Commercial.PIView)]
    public async Task<IActionResult> ProformaInvoicePdf(Guid id, CancellationToken ct = default)
    {
        try
        {
            var pdf = await pdfService.ProformaInvoicePdfAsync(id, currentUser.TenantId, ct);
            return File(pdf, "application/pdf", $"ProformaInvoice-{id:N}.pdf");
        }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
    }

    [HttpGet("orders/{id:guid}/pdf")]
    [RequirePermission(PermissionCodes.Commercial.OrdersView)]
    public async Task<IActionResult> SalesOrderPdf(Guid id, CancellationToken ct = default)
    {
        try
        {
            var pdf = await pdfService.SalesOrderPdfAsync(id, currentUser.TenantId, ct);
            return File(pdf, "application/pdf", $"SalesOrder-{id:N}.pdf");
        }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
    }
}

public record ConfirmOrderRequest(DateOnly ConfirmedDeliveryDate, Guid? ConfirmationDocumentId);
