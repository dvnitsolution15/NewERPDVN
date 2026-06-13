using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.WhatsApp.Application.DTOs;
using DVN.EOS.WhatsApp.Domain;

namespace DVN.EOS.WhatsApp.Application.Services;

public interface IWhatsAppRepository
{
    // Conversations
    Task<WhatsAppConversation?> GetConversationByPhoneAsync(string phone, TenantId tenantId, CancellationToken ct = default);
    Task<WhatsAppConversation?> GetConversationByIdAsync(Guid id, TenantId tenantId, CancellationToken ct = default);
    Task<List<ConversationDto>> GetConversationsAsync(TenantId tenantId, string? status, string? tag, string? search, int page, int pageSize, CancellationToken ct = default);
    Task SaveConversationAsync(WhatsAppConversation conversation, CancellationToken ct = default);

    // Contacts
    Task<WhatsAppContact?> GetContactByPhoneAsync(string phone, TenantId tenantId, CancellationToken ct = default);
    Task<WhatsAppContact> GetOrCreateContactAsync(string phone, string? profileName, TenantId tenantId, UserId systemUserId, CancellationToken ct = default);
    Task SaveContactAsync(WhatsAppContact contact, CancellationToken ct = default);

    // Messages
    Task<List<MessageDto>> GetMessagesAsync(Guid conversationId, TenantId tenantId, int page, int pageSize, CancellationToken ct = default);
    Task<WhatsAppMessage?> GetMessageByIdAsync(Guid id, TenantId tenantId, CancellationToken ct = default);
    Task<WhatsAppMessage?> GetMessageByMetaIdAsync(string metaId, TenantId tenantId, CancellationToken ct = default);
    Task<WhatsAppMessage?> GetPendingDraftAsync(Guid conversationId, TenantId tenantId, CancellationToken ct = default);
    Task SaveMessageAsync(WhatsAppMessage message, CancellationToken ct = default);

    // Templates
    Task<List<WhatsAppTemplate>> GetApprovedTemplatesAsync(TenantId tenantId, CancellationToken ct = default);
    Task<WhatsAppTemplate?> GetTemplateByIdAsync(Guid id, TenantId tenantId, CancellationToken ct = default);
    Task SaveTemplateAsync(WhatsAppTemplate template, CancellationToken ct = default);

    // Context for AI
    Task<List<string>> GetConversationContextAsync(Guid conversationId, TenantId tenantId, int lastN = 10, CancellationToken ct = default);
}

public interface IWhatsAppSenderService
{
    Task<(bool Success, string? MetaMessageId, string? ErrorMessage)> SendTextAsync(
        string toPhone, string text, TenantId tenantId, CancellationToken ct = default);

    Task<(bool Success, string? MetaMessageId, string? ErrorMessage)> SendTemplateAsync(
        string toPhone, string templateName, string languageCode,
        IEnumerable<string> bodyVariables, TenantId tenantId, CancellationToken ct = default);

    Task<bool> MarkMessageReadAsync(string metaMessageId, TenantId tenantId, CancellationToken ct = default);
}

public interface IAIReplyService
{
    Task<(string Reply, int InputTokens, int OutputTokens, string ModelName)> GenerateReplyAsync(
        string incomingMessage,
        IEnumerable<string> conversationHistory,
        string? businessContext,
        TenantId tenantId,
        CancellationToken ct = default);
}

public interface IWhatsAppChatHub
{
    Task NewMessageReceived(ConversationDto conversation, MessageDto message);
    Task DraftReady(Guid conversationId, MessageDto draft);
    Task MessageStatusUpdated(Guid messageId, string newStatus);
    Task ConversationUpdated(ConversationDto conversation);
}
