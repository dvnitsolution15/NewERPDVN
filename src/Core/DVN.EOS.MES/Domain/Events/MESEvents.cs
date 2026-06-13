using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.MES.Domain.Events;

public record ProductionOrderCreatedEvent(TenantId TenantId, Guid ProductionOrderId, Guid SalesOrderId)
    : DomainEvent(TenantId);

public record ProductionOrderStartedEvent(TenantId TenantId, Guid ProductionOrderId, DateTimeOffset StartedAt)
    : DomainEvent(TenantId);

public record JobCardStartedEvent(
    TenantId TenantId,
    Guid JobCardId,
    Guid ProductionOrderId,
    string StageName,
    IReadOnlyList<Guid> AssignedEmployeeIds)
    : DomainEvent(TenantId);

public record JobCardCompletedEvent(
    TenantId TenantId,
    Guid JobCardId,
    Guid ProductionOrderId,
    string StageName,
    int OutputQty,
    int RejectQty,
    int ActualTimeMinutes,
    decimal LaborCost,
    decimal MachineCost)
    : DomainEvent(TenantId);

public record MaterialIssuedToJobCardEvent(
    TenantId TenantId,
    Guid JobCardId,
    Guid ProductionOrderId,
    Guid InventoryItemId,
    string MaterialType,
    decimal WeightGrams)
    : DomainEvent(TenantId);

public record MaterialReturnedFromJobCardEvent(
    TenantId TenantId,
    Guid JobCardId,
    Guid ProductionOrderId,
    Guid InventoryItemId,
    decimal WeightGrams)
    : DomainEvent(TenantId);

public record AllJobCardsCompletedEvent(TenantId TenantId, Guid ProductionOrderId)
    : DomainEvent(TenantId);

public record ProductionOrderQCPassedEvent(TenantId TenantId, Guid ProductionOrderId, Guid SalesOrderId)
    : DomainEvent(TenantId);

public record ProductionOrderQCFailedEvent(TenantId TenantId, Guid ProductionOrderId, IReadOnlyList<string> DefectTypes)
    : DomainEvent(TenantId);

public record ProductionOrderCompletedEvent(
    TenantId TenantId,
    Guid ProductionOrderId,
    Guid SalesOrderId,
    int TotalOutputQty,
    decimal TotalActualCost)
    : DomainEvent(TenantId);

public record ExcessMetalLossDetectedEvent(
    TenantId TenantId,
    Guid ProductionOrderId,
    string MetalType,
    decimal AllowableLossGrams,
    decimal ActualLossGrams,
    decimal ExcessLossGrams)
    : DomainEvent(TenantId);

public record ProductionMediaUploadedEvent(
    TenantId TenantId,
    Guid JobCardId,
    Guid ProductionOrderId,
    string MediaType,
    string BlobUri)
    : DomainEvent(TenantId);
