using DVN.EOS.Commercial.Application.DTOs;
using DVN.EOS.Commercial.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using FluentValidation;

namespace DVN.EOS.Commercial.Application.Commands;

// ── Generate Quotation ───────────────────────────────────────
public record GenerateQuotationCommand(
    Guid RFQId,
    Guid? CostingVersionId,
    DateOnly ValidUntilDate,
    string? PaymentTerms,
    string? DeliveryTerms,
    string? Notes,
    List<QuotationLineInput> LineItems) : ICommand<QuotationDto>;

public record QuotationLineInput(
    Guid? DesignId,
    string ProductDescription,
    string? MetalSpec,
    string? StoneSpec,
    string? FinishType,
    int Quantity,
    decimal UnitPrice,
    string CurrencyCode,
    int? DeliveryDays,
    int Sequence);

public class GenerateQuotationCommandHandler(
    IRFQRepository rfqRepo,
    IQuotationRepository quotationRepo,
    ISequenceGenerator sequences,
    ICurrentUserService currentUser) : ICommandHandler<GenerateQuotationCommand, QuotationDto>
{
    public async Task<Result<QuotationDto>> Handle(GenerateQuotationCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Commercial.QuotationsGenerate))
            return Result<QuotationDto>.Forbidden();

        var rfq = await rfqRepo.GetByIdAsync(cmd.RFQId, currentUser.TenantId, ct);
        if (rfq is null) return Result<QuotationDto>.NotFound("RFQ", cmd.RFQId);
        if (rfq.CustomerId is null)
            return Result<QuotationDto>.BusinessRuleViolation("RFQ must be linked to a customer before generating a quotation.");

        var quotationNumber = await sequences.NextAsync(currentUser.TenantId, SequenceCodes.Quotation, ct);
        var lineItems = cmd.LineItems.Select(li => QuotationLineItem.Create(
            Guid.Empty, li.DesignId, li.ProductDescription, li.MetalSpec, li.StoneSpec,
            li.FinishType, li.Quantity, li.UnitPrice, li.CurrencyCode, li.DeliveryDays, li.Sequence)).ToList();

        var quotation = Quotation.Create(
            currentUser.TenantId, quotationNumber, cmd.RFQId, rfq.CustomerId.Value,
            cmd.CostingVersionId, cmd.ValidUntilDate, cmd.PaymentTerms, cmd.DeliveryTerms,
            cmd.Notes, lineItems, currentUser.UserId);

        await quotationRepo.SaveAsync(quotation, ct);
        rfq.AttachQuotation(quotation.Id, currentUser.UserId);
        await rfqRepo.SaveAsync(rfq, ct);

        return Result<QuotationDto>.Success(new QuotationDto(
            quotation.Id, quotation.QuotationNumber, quotation.RFQId, quotation.CustomerId,
            quotation.QuotationDate, quotation.ValidUntilDate, quotation.TotalValue,
            quotation.CurrencyCode, quotation.Status.ToString(), quotation.IsExpired,
            quotation.LineItems.Select(li => new QuotationLineDto(
                li.Id, li.DesignId, li.ProductDescription, li.MetalSpec, li.StoneSpec,
                li.Quantity, li.UnitPrice, li.TotalPrice, li.CurrencyCode, li.DeliveryDays))
            .ToList(), quotation.CreatedAt));
    }
}

// ── Generate Proforma Invoice ────────────────────────────────
public record GenerateProformaInvoiceCommand(
    Guid QuotationId,
    DateOnly ExpiryDate,
    string? PaymentTerms,
    decimal? AdvanceRequired,
    decimal? AdvancePct,
    string? BankingDetails) : ICommand<ProformaInvoiceDto>;

public class GenerateProformaInvoiceCommandHandler(
    IQuotationRepository quotationRepo,
    IRFQRepository rfqRepo,
    IProformaInvoiceRepository piRepo,
    ISequenceGenerator sequences,
    ICurrentUserService currentUser) : ICommandHandler<GenerateProformaInvoiceCommand, ProformaInvoiceDto>
{
    public async Task<Result<ProformaInvoiceDto>> Handle(GenerateProformaInvoiceCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Commercial.PIGenerate))
            return Result<ProformaInvoiceDto>.Forbidden();

        var quotation = await quotationRepo.GetByIdAsync(cmd.QuotationId, currentUser.TenantId, ct);
        if (quotation is null) return Result<ProformaInvoiceDto>.NotFound("Quotation", cmd.QuotationId);

        var piNumber = await sequences.NextAsync(currentUser.TenantId, SequenceCodes.ProformaInvoice, ct);
        var lineItems = quotation.LineItems.Select((li, i) => PILineItem.Create(
            Guid.Empty, li.Id, li.DesignId, li.ProductDescription, li.MetalSpec, li.StoneSpec,
            li.Quantity, li.UnitPrice, li.CurrencyCode, i + 1)).ToList();

        var pi = ProformaInvoice.Create(
            currentUser.TenantId, piNumber, cmd.QuotationId, quotation.CustomerId,
            cmd.ExpiryDate, cmd.PaymentTerms, cmd.AdvanceRequired, cmd.AdvancePct,
            cmd.BankingDetails, lineItems, currentUser.UserId);

        await piRepo.SaveAsync(pi, ct);

        // Link PI to the RFQ
        var rfq = await rfqRepo.GetByIdAsync(quotation.RFQId, currentUser.TenantId, ct);
        rfq?.AttachPI(pi.Id, currentUser.UserId);
        if (rfq is not null) await rfqRepo.SaveAsync(rfq, ct);

        return Result<ProformaInvoiceDto>.Success(new ProformaInvoiceDto(
            pi.Id, pi.PINumber, pi.QuotationId, pi.CustomerId,
            pi.PIDate, pi.ExpiryDate, pi.TotalValue, pi.CurrencyCode,
            pi.Status.ToString(), pi.IsExpired, pi.CreatedAt));
    }
}

// ── Create Sales Order ───────────────────────────────────────
public record CreateSalesOrderCommand(
    Guid PIId,
    DateOnly? RequestedDeliveryDate,
    string? PaymentTerms,
    string? SpecialInstructions) : ICommand<SalesOrderDto>;

public class CreateSalesOrderCommandHandler(
    IProformaInvoiceRepository piRepo,
    IRFQRepository rfqRepo,
    ISalesOrderRepository orderRepo,
    ISequenceGenerator sequences,
    ICurrentUserService currentUser,
    INotificationService notifications) : ICommandHandler<CreateSalesOrderCommand, SalesOrderDto>
{
    public async Task<Result<SalesOrderDto>> Handle(CreateSalesOrderCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Commercial.OrdersConfirm))
            return Result<SalesOrderDto>.Forbidden();

        var pi = await piRepo.GetByIdAsync(cmd.PIId, currentUser.TenantId, ct);
        if (pi is null) return Result<SalesOrderDto>.NotFound("ProformaInvoice", cmd.PIId);
        if (pi.Status != PIStatus.Accepted)
            return Result<SalesOrderDto>.BusinessRuleViolation("Proforma Invoice must be accepted before creating a Sales Order.");

        var orderNumber = await sequences.NextAsync(currentUser.TenantId, SequenceCodes.SalesOrder, ct);
        var lineItems = pi.LineItems.Select((li, i) => OrderLineItem.Create(
            Guid.Empty, li.Id, li.DesignId, li.ProductDescription, li.MetalSpec, li.StoneSpec,
            null, li.Quantity, li.UnitPrice, li.CurrencyCode, null, i + 1)).ToList();

        var order = SalesOrder.Create(
            currentUser.TenantId, orderNumber, cmd.PIId, pi.CustomerId,
            currentUser.UserId, cmd.RequestedDeliveryDate, cmd.PaymentTerms,
            cmd.SpecialInstructions, lineItems, 0, 0, currentUser.UserId);

        await orderRepo.SaveAsync(order, ct);

        // Mark RFQ as Won
        var rfq = await rfqRepo.GetByIdAsync(pi.QuotationId, currentUser.TenantId, ct);
        rfq?.MarkWon(order.Id, currentUser.UserId);
        if (rfq is not null) await rfqRepo.SaveAsync(rfq, ct);

        await notifications.SendAsync(new NotificationRequest(
            currentUser.TenantId, "SALES_ORDER_CREATED", null, null,
            new() { ["OrderNumber"] = orderNumber, ["TotalValue"] = order.TotalValue.ToString("F2") },
            ["InApp"]), ct);

        return Result<SalesOrderDto>.Success(new SalesOrderDto(
            order.Id, order.OrderNumber, order.CustomerId, order.OrderDate,
            order.RequestedDeliveryDate, order.ConfirmedDeliveryDate, order.ActualDeliveryDate,
            order.TotalValue, order.NetPayable, order.CurrencyCode, order.Status.ToString(),
            order.LineItems.Count, order.ActualGrossMarginPct, order.CreatedAt));
    }
}

// ── Confirm Sales Order ──────────────────────────────────────
public record ConfirmSalesOrderCommand(
    Guid OrderId,
    DateOnly ConfirmedDeliveryDate,
    Guid? ConfirmationDocumentId) : ICommand<SalesOrderDto>;

public class ConfirmSalesOrderCommandHandler(
    ISalesOrderRepository orderRepo,
    ICurrentUserService currentUser,
    INotificationService notifications) : ICommandHandler<ConfirmSalesOrderCommand, SalesOrderDto>
{
    public async Task<Result<SalesOrderDto>> Handle(ConfirmSalesOrderCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Commercial.OrdersConfirm))
            return Result<SalesOrderDto>.Forbidden();

        var order = await orderRepo.GetByIdAsync(cmd.OrderId, currentUser.TenantId, ct);
        if (order is null) return Result<SalesOrderDto>.NotFound("SalesOrder", cmd.OrderId);

        try { order.Confirm(cmd.ConfirmedDeliveryDate, cmd.ConfirmationDocumentId, currentUser.UserId); }
        catch (InvalidOperationException ex) { return Result<SalesOrderDto>.BusinessRuleViolation(ex.Message); }

        await orderRepo.SaveAsync(order, ct);

        await notifications.SendAsync(new NotificationRequest(
            currentUser.TenantId, "SALES_ORDER_CONFIRMED", null, null,
            new() { ["OrderNumber"] = order.OrderNumber,
                    ["DeliveryDate"] = cmd.ConfirmedDeliveryDate.ToString("yyyy-MM-dd") },
            ["InApp"]), ct);

        return Result<SalesOrderDto>.Success(new SalesOrderDto(
            order.Id, order.OrderNumber, order.CustomerId, order.OrderDate,
            order.RequestedDeliveryDate, order.ConfirmedDeliveryDate, order.ActualDeliveryDate,
            order.TotalValue, order.NetPayable, order.CurrencyCode, order.Status.ToString(),
            order.LineItems.Count, order.ActualGrossMarginPct, order.CreatedAt));
    }
}

// ── Accept Proforma Invoice ──────────────────────────────────
public record AcceptProformaInvoiceCommand(Guid PIId) : ICommand;

public class AcceptProformaInvoiceCommandHandler(
    IProformaInvoiceRepository piRepo,
    ICurrentUserService currentUser) : ICommandHandler<AcceptProformaInvoiceCommand>
{
    public async Task<Result> Handle(AcceptProformaInvoiceCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Commercial.PIGenerate))
            return Result.Forbidden();

        var pi = await piRepo.GetByIdAsync(cmd.PIId, currentUser.TenantId, ct);
        if (pi is null) return Result.NotFound("ProformaInvoice", cmd.PIId);

        try { pi.Accept(currentUser.UserId); }
        catch (InvalidOperationException ex) { return Result.BusinessRuleViolation(ex.Message); }

        await piRepo.SaveAsync(pi, ct);
        return Result.Success();
    }
}

// ── Cancel Sales Order ───────────────────────────────────────
public record CancelSalesOrderCommand(Guid OrderId, string Reason) : ICommand;

public class CancelSalesOrderCommandHandler(
    ISalesOrderRepository orderRepo,
    ICurrentUserService currentUser) : ICommandHandler<CancelSalesOrderCommand>
{
    public async Task<Result> Handle(CancelSalesOrderCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Commercial.OrdersCancel))
            return Result.Forbidden();

        var order = await orderRepo.GetByIdAsync(cmd.OrderId, currentUser.TenantId, ct);
        if (order is null) return Result.NotFound("SalesOrder", cmd.OrderId);

        try { order.Cancel(cmd.Reason, currentUser.UserId); }
        catch (InvalidOperationException ex) { return Result.BusinessRuleViolation(ex.Message); }

        await orderRepo.SaveAsync(order, ct);
        return Result.Success();
    }
}
