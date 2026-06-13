using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.SharedKernel.ValueObjects;

public record AuditStamp(UserId ChangedBy, DateTimeOffset ChangedAt, string? IpAddress = null)
{
    public static AuditStamp Now(UserId changedBy, string? ipAddress = null) =>
        new(changedBy, DateTimeOffset.UtcNow, ipAddress);

    public static AuditStamp System() =>
        new(UserId.System, DateTimeOffset.UtcNow, "system");
}
