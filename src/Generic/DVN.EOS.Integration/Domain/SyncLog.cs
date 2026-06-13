using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Integration.Domain;

public class SyncLog : Entity<Guid>
{
    public TenantId TenantId { get; private set; } = default!;
    public string Direction { get; private set; } = default!;
    public string IntegrationSystem { get; private set; } = default!;
    public string EntityType { get; private set; } = default!;
    public string? ExternalEntityId { get; private set; }
    public string? InternalEntityId { get; private set; }
    public string Status { get; private set; } = default!;
    public string? ErrorDetail { get; private set; }
    public DateTimeOffset SyncedAt { get; private set; }

    private SyncLog() { }

    public static SyncLog Create(TenantId tenantId, string direction, string system,
        string entityType, string? externalId, string? internalId, string status, string? error) =>
        new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, Direction = direction,
            IntegrationSystem = system, EntityType = entityType, ExternalEntityId = externalId,
            InternalEntityId = internalId, Status = status, ErrorDetail = error,
            SyncedAt = DateTimeOffset.UtcNow
        };
}

public class CarrierAPILog : Entity<Guid>
{
    public TenantId TenantId { get; private set; } = default!;
    public string CarrierCode { get; private set; } = default!;
    public string OperationType { get; private set; } = default!;
    public string? RequestUrl { get; private set; }
    public string? RequestPayload { get; private set; }
    public string? ResponsePayload { get; private set; }
    public int? HttpStatusCode { get; private set; }
    public bool IsSuccess { get; private set; }
    public string? ErrorMessage { get; private set; }
    public Guid? ShipmentId { get; private set; }
    public DateTimeOffset CalledAt { get; private set; }

    private CarrierAPILog() { }

    public static CarrierAPILog Create(TenantId tenantId, string carrier, string operation,
        string? url, string? request, string? response, int? statusCode, bool success,
        string? error, Guid? shipmentId) =>
        new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, CarrierCode = carrier,
            OperationType = operation, RequestUrl = url, RequestPayload = request,
            ResponsePayload = response, HttpStatusCode = statusCode, IsSuccess = success,
            ErrorMessage = error, ShipmentId = shipmentId, CalledAt = DateTimeOffset.UtcNow
        };
}
