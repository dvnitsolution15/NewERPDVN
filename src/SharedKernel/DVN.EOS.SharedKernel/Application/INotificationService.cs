using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.SharedKernel.Application;

public record NotificationRequest(
    TenantId TenantId,
    string EventCode,
    UserId? RecipientUserId,
    string? RecipientEmail,
    Dictionary<string, string> Variables,
    string[]? Channels = null);

public interface INotificationService
{
    Task SendAsync(NotificationRequest request, CancellationToken ct = default);
    Task SendBulkAsync(IEnumerable<NotificationRequest> requests, CancellationToken ct = default);
}
