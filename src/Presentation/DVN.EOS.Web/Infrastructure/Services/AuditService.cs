using DVN.EOS.Platform.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using System.Text.Json;

namespace DVN.EOS.Web.Infrastructure.Services;

public class AuditService(EosDbContext db) : IAuditService
{
    private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = false };

    public async Task LogAsync(AuditEntry entry, CancellationToken ct = default)
    {
        var auditEntry = SystemAuditEntry.Create(
            tenantId: entry.TenantId,
            entityType: entry.EntityType,
            entityId: entry.EntityId,
            action: entry.Action,
            changedBy: entry.ChangedBy,
            ipAddress: entry.IpAddress,
            oldValues: entry.OldValues is not null
                ? JsonSerializer.Serialize(entry.OldValues, _jsonOptions) : null,
            newValues: entry.NewValues is not null
                ? JsonSerializer.Serialize(entry.NewValues, _jsonOptions) : null);

        db.SystemAuditLog.Add(auditEntry);
        await db.SaveChangesAsync(ct);
    }
}
