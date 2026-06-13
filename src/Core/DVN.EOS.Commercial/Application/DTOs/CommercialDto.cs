namespace DVN.EOS.Commercial.Application.DTOs;

public record RFQDto(
    Guid RFQId,
    string RFQNumber,
    Guid? CustomerId,
    string? ProspectName,
    string Source,
    string Title,
    string? Description,
    string? ProductCategory,
    int? QuantityRequired,
    decimal? TargetPrice,
    string? TargetCurrency,
    DateOnly? RequiredByDate,
    Guid? AssignedTo,
    Guid? CostingId,
    Guid? QuotationId,
    Guid? PIId,
    Guid? SalesOrderId,
    string Status,
    DateTimeOffset CreatedAt,
    int NegotiationRoundCount);

public record RFQListItemDto(
    Guid RFQId,
    string RFQNumber,
    string? CustomerName,
    string Source,
    string Title,
    string Status,
    Guid? AssignedTo,
    DateTimeOffset CreatedAt,
    int DaysInCurrentStatus);

public record QuotationDto(
    Guid QuotationId,
    string QuotationNumber,
    Guid RFQId,
    Guid CustomerId,
    DateOnly QuotationDate,
    DateOnly ValidUntilDate,
    decimal TotalValue,
    string CurrencyCode,
    string Status,
    bool IsExpired,
    List<QuotationLineDto> LineItems,
    DateTimeOffset CreatedAt);

public record QuotationLineDto(
    Guid LineId,
    Guid? DesignId,
    string ProductDescription,
    string? MetalSpec,
    string? StoneSpec,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice,
    string CurrencyCode,
    int? DeliveryDays);

public record ProformaInvoiceDto(
    Guid PIId,
    string PINumber,
    Guid QuotationId,
    Guid CustomerId,
    DateOnly PIDate,
    DateOnly ExpiryDate,
    decimal TotalValue,
    string CurrencyCode,
    string Status,
    bool IsExpired,
    DateTimeOffset CreatedAt);

public record SalesOrderDto(
    Guid OrderId,
    string OrderNumber,
    Guid CustomerId,
    DateOnly OrderDate,
    DateOnly? RequestedDeliveryDate,
    DateOnly? ConfirmedDeliveryDate,
    DateOnly? ActualDeliveryDate,
    decimal TotalValue,
    decimal NetPayable,
    string CurrencyCode,
    string Status,
    int LineItemCount,
    decimal? ActualGrossMarginPct,
    DateTimeOffset CreatedAt);

public record SalesOrderDetailDto(
    Guid OrderId,
    string OrderNumber,
    Guid CustomerId,
    DateOnly OrderDate,
    DateOnly? RequestedDeliveryDate,
    DateOnly? ConfirmedDeliveryDate,
    DateOnly? ActualDeliveryDate,
    decimal TotalValue,
    decimal TaxAmount,
    decimal DiscountAmount,
    decimal NetPayable,
    string CurrencyCode,
    string? PaymentTerms,
    string? SpecialInstructions,
    string Status,
    List<OrderLineDto> LineItems,
    List<OrderAmendmentDto> Amendments,
    decimal? ActualGrossMarginPct,
    decimal TotalLandedCost,
    DateTimeOffset CreatedAt);

public record OrderLineDto(
    Guid LineId,
    Guid? DesignId,
    string ProductDescription,
    string? MetalSpec,
    string? StoneSpec,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice,
    string CurrencyCode,
    string? ProductionStatus);

public record OrderAmendmentDto(
    Guid AmendmentId,
    int AmendmentNumber,
    string AmendmentType,
    string? FieldChanged,
    string? PreviousValue,
    string? NewValue,
    string Reason,
    string Status,
    DateTimeOffset RequestedAt);
