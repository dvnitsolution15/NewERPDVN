using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Costing.Domain.Events;

public record CostingSubmittedEvent(TenantId TenantId, Guid CostingId, Guid? RFQId)
    : DomainEvent(TenantId);

public record CostingApprovedEvent(
    TenantId TenantId,
    Guid CostingId,
    Guid? RFQId,
    decimal TotalCost,
    decimal SellingPrice,
    decimal GrossMarginPct)
    : DomainEvent(TenantId);

public record CostingRejectedEvent(TenantId TenantId, Guid CostingId, string Reason)
    : DomainEvent(TenantId);

public record MarginBelowThresholdEvent(
    TenantId TenantId,
    Guid CostingId,
    decimal ActualMarginPct,
    decimal ThresholdPct)
    : DomainEvent(TenantId);
