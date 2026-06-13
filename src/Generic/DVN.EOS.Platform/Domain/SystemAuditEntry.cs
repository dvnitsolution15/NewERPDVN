using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Platform.Domain;

public class SystemAuditEntry
{
    public Guid LogId { get; private set; }
    public TenantId TenantId { get; private set; } = default!;
    public string EntityType { get; private set; } = default!;
    public string EntityId { get; private set; } = default!;
    public string Action { get; private set; } = default!;
    public UserId ChangedBy { get; private set; } = default!;
    public string? ChangedByName { get; private set; }
    public string? IpAddress { get; private set; }
    public string? OldValues { get; private set; }
    public string? NewValues { get; private set; }
    public DateTimeOffset ChangedAt { get; private set; }

    private SystemAuditEntry() { }

    public static SystemAuditEntry Create(
        TenantId tenantId,
        string entityType,
        string entityId,
        string action,
        UserId changedBy,
        string? changedByName = null,
        string? ipAddress = null,
        string? oldValues = null,
        string? newValues = null)
    {
        return new SystemAuditEntry
        {
            LogId = Guid.NewGuid(),
            TenantId = tenantId,
            EntityType = entityType,
            EntityId = entityId,
            Action = action,
            ChangedBy = changedBy,
            ChangedByName = changedByName,
            IpAddress = ipAddress,
            OldValues = oldValues,
            NewValues = newValues,
            ChangedAt = DateTimeOffset.UtcNow
        };
    }
}
