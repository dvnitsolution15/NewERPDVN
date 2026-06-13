using DVN.EOS.SharedKernel.Application;

namespace DVN.EOS.Web.Infrastructure.Services;

/// <summary>
/// Stub notification service — logs notifications but does not deliver them.
/// Replace with real implementation (Email/SMS/WhatsApp/SignalR) in a later phase.
/// </summary>
public class StubNotificationService(ILogger<StubNotificationService> logger) : INotificationService
{
    public Task SendAsync(NotificationRequest request, CancellationToken ct = default)
    {
        logger.LogInformation(
            "[NOTIFICATION] Event={EventCode} Tenant={TenantId} Recipient={Recipient} Channels={Channels}",
            request.EventCode, request.TenantId.Value,
            request.RecipientEmail ?? request.RecipientUserId?.Value.ToString() ?? "broadcast",
            string.Join(",", request.Channels ?? []));
        return Task.CompletedTask;
    }

    public Task SendBulkAsync(IEnumerable<NotificationRequest> requests, CancellationToken ct = default)
    {
        foreach (var req in requests) _ = SendAsync(req, ct);
        return Task.CompletedTask;
    }
}
