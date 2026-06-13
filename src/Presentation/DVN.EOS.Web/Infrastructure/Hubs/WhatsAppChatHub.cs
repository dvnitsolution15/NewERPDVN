using DVN.EOS.WhatsApp.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DVN.EOS.Web.Infrastructure.Hubs;

/// <summary>
/// SignalR hub for real-time WhatsApp chat updates in the admin panel.
/// Clients connect to receive live message notifications.
/// </summary>
[Authorize]
public class WhatsAppChatHub : Hub<IWhatsAppChatClient>
{
    // Group naming: tenant-specific so data doesn't cross tenants
    private static string TenantGroup(string tenantId) => $"wa-tenant-{tenantId}";
    private static string ConversationGroup(string convId) => $"wa-conv-{convId}";

    public override async Task OnConnectedAsync()
    {
        var tenantId = Context.User?.FindFirst("tenant_id")?.Value;
        if (tenantId is not null)
            await Groups.AddToGroupAsync(Context.ConnectionId, TenantGroup(tenantId));
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var tenantId = Context.User?.FindFirst("tenant_id")?.Value;
        if (tenantId is not null)
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, TenantGroup(tenantId));
        await base.OnDisconnectedAsync(exception);
    }

    // Client calls this to subscribe to a specific conversation
    public async Task SubscribeToConversation(string conversationId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, ConversationGroup(conversationId));
    }

    public async Task UnsubscribeFromConversation(string conversationId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, ConversationGroup(conversationId));
    }
}

/// <summary>
/// Typed hub interface — strongly typed SignalR methods sent to clients.
/// </summary>
public interface IWhatsAppChatClient
{
    // New message arrived (incoming from customer)
    Task NewMessageReceived(ConversationDto conversation, MessageDto message);

    // AI draft is ready for review
    Task DraftReady(Guid conversationId, MessageDto draft);

    // Message status changed (sent/delivered/read/failed)
    Task MessageStatusUpdated(Guid messageId, string newStatus, string? metaMessageId);

    // Conversation metadata updated (unread count, tag, assignment)
    Task ConversationUpdated(ConversationDto conversation);

    // Agent typing indicator
    Task AgentTyping(string agentName, bool isTyping);
}

/// <summary>
/// Service to push events to SignalR clients — injected into controllers and handlers.
/// </summary>
public class WhatsAppHubNotifier(IHubContext<WhatsAppChatHub, IWhatsAppChatClient> hub)
{
    public async Task NotifyNewMessage(string tenantId, ConversationDto conversation, MessageDto message)
    {
        // Notify all agents in this tenant
        await hub.Clients.Group($"wa-tenant-{tenantId}").NewMessageReceived(conversation, message);
        // Also notify anyone subscribed to this specific conversation
        await hub.Clients.Group($"wa-conv-{conversation.ConversationId}").NewMessageReceived(conversation, message);
    }

    public async Task NotifyDraftReady(string tenantId, Guid conversationId, MessageDto draft)
    {
        await hub.Clients.Group($"wa-tenant-{tenantId}").DraftReady(conversationId, draft);
        await hub.Clients.Group($"wa-conv-{conversationId}").DraftReady(conversationId, draft);
    }

    public async Task NotifyMessageStatusUpdate(string tenantId, Guid messageId, string status, string? metaId)
    {
        await hub.Clients.Group($"wa-tenant-{tenantId}").MessageStatusUpdated(messageId, status, metaId);
    }

    public async Task NotifyConversationUpdated(string tenantId, ConversationDto conversation)
    {
        await hub.Clients.Group($"wa-tenant-{tenantId}").ConversationUpdated(conversation);
    }
}
