using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.SharedKernel.Application;

public record AuditEntry(
    TenantId TenantId,
    string EntityType,
    string EntityId,
    string Action,
    UserId ChangedBy,
    string? IpAddress,
    object? OldValues,
    object? NewValues);

public interface IAuditService
{
    Task LogAsync(AuditEntry entry, CancellationToken ct = default);
}
