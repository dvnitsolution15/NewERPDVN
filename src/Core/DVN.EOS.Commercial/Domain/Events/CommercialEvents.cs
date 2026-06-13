using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Commercial.Domain.Events;

public record RFQReceivedEvent(TenantId TenantId, Guid RFQId, Guid? CustomerId, string Source)
    : DomainEvent(TenantId);

public record RFQAssignedEvent(TenantId TenantId, Guid RFQId, UserId AssignedTo)
    : DomainEvent(TenantId);

public record QuotationGeneratedEvent(TenantId TenantId, Guid RFQId, Guid QuotationId)
    : DomainEvent(TenantId);

public record QuotationSentEvent(TenantId TenantId, Guid QuotationId, Guid CustomerId)
    : DomainEvent(TenantId);

public record ProformaInvoiceGeneratedEvent(TenantId TenantId, Guid PIId, Guid RFQId, Guid CustomerId)
    : DomainEvent(TenantId);

public record ProformaInvoiceAcceptedEvent(TenantId TenantId, Guid PIId, Guid CustomerId)
    : DomainEvent(TenantId);

public record RFQWonEvent(TenantId TenantId, Guid RFQId, Guid SalesOrderId)
    : DomainEvent(TenantId);

public record RFQLostEvent(TenantId TenantId, Guid RFQId, string Reason)
    : DomainEvent(TenantId);

public record SalesOrderCreatedEvent(TenantId TenantId, Guid OrderId, Guid CustomerId, decimal TotalValue, string Currency)
    : DomainEvent(TenantId);

public record SalesOrderConfirmedEvent(TenantId TenantId, Guid OrderId, Guid CustomerId, DateOnly ConfirmedDeliveryDate)
    : DomainEvent(TenantId);

public record SalesOrderAmendedEvent(TenantId TenantId, Guid OrderId, Guid AmendmentId, string AmendmentType)
    : DomainEvent(TenantId);

public record SalesOrderCancelledEvent(TenantId TenantId, Guid OrderId, string Reason)
    : DomainEvent(TenantId);

public record SalesOrderDeliveredEvent(TenantId TenantId, Guid OrderId, Guid CustomerId)
    : DomainEvent(TenantId);

public record SalesOrderClosedEvent(TenantId TenantId, Guid OrderId, decimal ActualGrossMarginPct)
    : DomainEvent(TenantId);
