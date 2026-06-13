using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.SharedKernel.ValueObjects;

namespace DVN.EOS.MetalAccounting.Domain.Events;

public record MetalReceivedEvent(TenantId TenantId, MetalIdentity Metal, decimal PureWeightGrams, Guid GRNId)
    : DomainEvent(TenantId);

public record MetalIssuedToProductionEvent(TenantId TenantId, MetalIdentity Metal, decimal PureWeightGrams, Guid ProductionOrderId)
    : DomainEvent(TenantId);

public record MetalReturnedFromProductionEvent(TenantId TenantId, MetalIdentity Metal, decimal PureWeightGrams, Guid ProductionOrderId)
    : DomainEvent(TenantId);

public record MetalRecoveryRecordedEvent(TenantId TenantId, MetalIdentity Metal, decimal PureWeightGrams, Guid RecoveryId)
    : DomainEvent(TenantId);

public record MetalLossRecordedEvent(TenantId TenantId, MetalIdentity Metal, decimal LossGrams, bool IsExcess)
    : DomainEvent(TenantId);

public record MetalAdjustmentPostedEvent(TenantId TenantId, MetalIdentity Metal, decimal AdjustmentGrams, string Reason)
    : DomainEvent(TenantId);

public record NegativeMetalBalanceDetectedEvent(TenantId TenantId, MetalIdentity Metal, decimal AttemptedDebitGrams, decimal CurrentBalance)
    : DomainEvent(TenantId);

public record MetalFixingConfirmedEvent(TenantId TenantId, Guid FixingId, Guid OrderId, decimal FixingRatePerGram)
    : DomainEvent(TenantId);
