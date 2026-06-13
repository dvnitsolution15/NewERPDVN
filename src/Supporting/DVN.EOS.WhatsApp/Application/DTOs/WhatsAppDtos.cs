namespace DVN.EOS.WhatsApp.Application.DTOs;

public record ConversationDto(
    Guid ConversationId,
    Guid ContactId,
    string PhoneNumber,
    string? ContactName,
    string Status,
    string Tag,
    int UnreadCount,
    DateTimeOffset LastMessageAt,
    string? LastMessagePreview,
    bool IsWithin24HourWindow,
    DateTimeOffset? WindowExpiresAt,
    string? AssignedAgentName,
    Guid? LinkedCustomerId);

public record MessageDto(
    Guid MessageId,
    Guid ConversationId,
    string PhoneNumber,
    string Direction,
    string Type,
    string Status,
    string? TextBody,
    string? MediaUrl,
    string? MediaCaption,
    bool IsAIGenerated,
    string? AIModel,
    string? AgentNote,
    string? MetaMessageId,
    string? ErrorMessage,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DeliveredAt,
    DateTimeOffset? ReadAt,
    string? SentByAgent,
    string? ApprovedByAgent);

public record ContactDto(
    Guid ContactId,
    string PhoneNumber,
    string? DisplayName,
    string? ProfileName,
    string Status,
    bool IsOptedIn,
    DateTimeOffset LastSeenAt,
    int TotalReceived,
    int TotalSent,
    Guid? LinkedCustomerId);

public record ChatWindowDto(
    ConversationDto Conversation,
    ContactDto Contact,
    List<MessageDto> Messages,
    MessageDto? PendingDraft);

// Webhook payloads from Meta
public record MetaWebhookPayload(string Object, List<MetaEntry> Entry);
public record MetaEntry(string Id, List<MetaChange> Changes);
public record MetaChange(MetaValue Value, string Field);
public record MetaValue(
    string MessagingProduct,
    MetaMetadata? Metadata,
    List<MetaContact>? Contacts,
    List<MetaIncomingMessage>? Messages,
    List<MetaStatus>? Statuses);
public record MetaMetadata(string DisplayPhoneNumber, string PhoneNumberId);
public record MetaContact(MetaProfile Profile, string WaId);
public record MetaProfile(string Name);
public record MetaIncomingMessage(string From, string Id, string Timestamp, string Type,
    MetaTextContent? Text, MetaMediaContent? Image, MetaMediaContent? Document,
    MetaMediaContent? Audio, MetaMediaContent? Video, MetaMediaContent? Sticker);
public record MetaTextContent(string Body);
public record MetaMediaContent(string Id, string? MimeType, string? Sha256, string? Caption, string? Filename);
public record MetaStatus(string Id, string Status, string Timestamp, string RecipientId, MetaConversation? Conversation);
public record MetaConversation(string Id, string? Origin);

// Send message requests
public record SendTextRequest(Guid ConversationId, string Text);
public record SendTemplateRequest(Guid ConversationId, Guid TemplateId, List<string> Variables);
public record ApproveDraftRequest(Guid MessageId, string? EditedText);
