using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Notifications.Domain;

public class NotificationEvent : Entity<Guid>
{
    public string EventCode { get; private set; } = default!;
    public string EventName { get; private set; } = default!;
    public string Module { get; private set; } = default!;
    public string? Description { get; private set; }
    public bool IsSystemEvent { get; private set; }

    private NotificationEvent() { }

    public static NotificationEvent Create(string code, string name, string module, string? description) =>
        new() { Id = Guid.NewGuid(), EventCode = code, EventName = name, Module = module, Description = description, IsSystemEvent = true };
}

public class InAppNotification : Entity<Guid>
{
    public TenantId TenantId { get; private set; } = default!;
    public UserId RecipientUserId { get; private set; } = default!;
    public string Title { get; private set; } = default!;
    public string Body { get; private set; } = default!;
    public string? ActionUrl { get; private set; }
    public bool IsRead { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private InAppNotification() { }

    public static InAppNotification Create(TenantId tenantId, UserId recipient, string title, string body, string? actionUrl) =>
        new() { Id = Guid.NewGuid(), TenantId = tenantId, RecipientUserId = recipient, Title = title, Body = body, ActionUrl = actionUrl, CreatedAt = DateTimeOffset.UtcNow };

    public void MarkRead() { IsRead = true; ReadAt = DateTimeOffset.UtcNow; }
}
