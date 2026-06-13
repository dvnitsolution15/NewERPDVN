using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.IAM.Domain;

public class AuthAuditEntry
{
    public Guid LogId { get; private set; }
    public TenantId? TenantId { get; private set; }
    public Guid? UserId { get; private set; }
    public string? Email { get; private set; }
    public string EventType { get; private set; } = default!;
    public string? IPAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public bool IsSuccess { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    private AuthAuditEntry() { }

    public static AuthAuditEntry Success(string eventType, Guid? userId, TenantId? tenantId, string? email, string? ip, string? ua) =>
        new()
        {
            LogId = Guid.NewGuid(), TenantId = tenantId, UserId = userId, Email = email,
            EventType = eventType, IPAddress = ip, UserAgent = ua,
            IsSuccess = true, OccurredAt = DateTimeOffset.UtcNow
        };

    public static AuthAuditEntry Failure(string eventType, string? email, string? ip, string failureReason) =>
        new()
        {
            LogId = Guid.NewGuid(), Email = email, EventType = eventType, IPAddress = ip,
            IsSuccess = false, FailureReason = failureReason, OccurredAt = DateTimeOffset.UtcNow
        };
}
