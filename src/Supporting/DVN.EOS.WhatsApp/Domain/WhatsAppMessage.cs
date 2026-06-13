using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.WhatsApp.Domain.Events;

namespace DVN.EOS.WhatsApp.Domain;

public enum MessageDirection { Incoming, Outgoing }
public enum MessageType { Text, Image, Document, Audio, Video, Location, Template, Interactive, Sticker }
public enum MessageStatus
{
    // Incoming
    Received,
    // Outgoing pipeline
    Draft,          // AI-generated, awaiting approval
    Approved,       // Approved by agent, queued to send
    Sent,           // Successfully delivered to Meta API
    Delivered,      // Delivered to recipient device
    Read,           // Read by recipient
    Failed          // Meta API returned error
}

public class WhatsAppMessage : AggregateRoot<Guid>
{
    public Guid ConversationId { get; private set; }
    public Guid ContactId { get; private set; }
    public string PhoneNumber { get; private set; } = default!;
    public MessageDirection Direction { get; private set; }
    public MessageType Type { get; private set; }
    public MessageStatus Status { get; private set; }

    // Message content
    public string? TextBody { get; private set; }
    public string? MediaUrl { get; private set; }
    public string? MediaMimeType { get; private set; }
    public string? MediaCaption { get; private set; }
    public string? TemplateId { get; private set; }
    public string? TemplateParameters { get; private set; }  // JSON array

    // Meta IDs
    public string? MetaMessageId { get; private set; }       // wamid from Meta
    public string? MetaStatusUpdateId { get; private set; }

    // AI fields
    public string? AIPromptTokens { get; private set; }      // context sent to OpenAI
    public string? AIResponse { get; private set; }          // raw AI-generated text
    public bool IsAIGenerated { get; private set; }
    public string? AIModel { get; private set; }
    public int? AIInputTokens { get; private set; }
    public int? AIOutputTokens { get; private set; }

    // Agent fields
    public UserId? SentByAgentId { get; private set; }
    public UserId? ApprovedByAgentId { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public string? AgentNote { get; private set; }

    // Timestamps
    public DateTimeOffset? DeliveredAt { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }
    public string? ErrorMessage { get; private set; }

    private WhatsAppMessage() { }

    // ── Factory: Incoming message from webhook ────────────────
    public static WhatsAppMessage CreateIncoming(
        TenantId tenantId,
        Guid conversationId,
        Guid contactId,
        string phoneNumber,
        string metaMessageId,
        MessageType type,
        string? textBody,
        string? mediaUrl,
        string? mediaCaption,
        string? mediaMimeType,
        UserId systemUserId)
    {
        var msg = new WhatsAppMessage
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ConversationId = conversationId,
            ContactId = contactId,
            PhoneNumber = phoneNumber,
            Direction = MessageDirection.Incoming,
            Type = type,
            Status = MessageStatus.Received,
            TextBody = textBody,
            MediaUrl = mediaUrl,
            MediaCaption = mediaCaption,
            MediaMimeType = mediaMimeType,
            MetaMessageId = metaMessageId
        };
        msg.SetCreated(systemUserId);

        msg.RaiseDomainEvent(new IncomingMessageReceivedEvent(tenantId, msg.Id, conversationId, contactId, phoneNumber, textBody ?? $"[{type}]"));
        return msg;
    }

    // ── Factory: AI-generated draft reply ────────────────────
    public static WhatsAppMessage CreateAIDraft(
        TenantId tenantId,
        Guid conversationId,
        Guid contactId,
        string phoneNumber,
        string aiGeneratedText,
        string promptContext,
        string modelName,
        int inputTokens,
        int outputTokens,
        UserId systemUserId)
    {
        var msg = new WhatsAppMessage
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ConversationId = conversationId,
            ContactId = contactId,
            PhoneNumber = phoneNumber,
            Direction = MessageDirection.Outgoing,
            Type = MessageType.Text,
            Status = MessageStatus.Draft,
            TextBody = aiGeneratedText,
            AIResponse = aiGeneratedText,
            AIPromptTokens = promptContext,
            IsAIGenerated = true,
            AIModel = modelName,
            AIInputTokens = inputTokens,
            AIOutputTokens = outputTokens
        };
        msg.SetCreated(systemUserId);
        return msg;
    }

    // ── Factory: Manual message by agent ─────────────────────
    public static WhatsAppMessage CreateManual(
        TenantId tenantId,
        Guid conversationId,
        Guid contactId,
        string phoneNumber,
        string text,
        UserId agentId)
    {
        var msg = new WhatsAppMessage
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ConversationId = conversationId,
            ContactId = contactId,
            PhoneNumber = phoneNumber,
            Direction = MessageDirection.Outgoing,
            Type = MessageType.Text,
            Status = MessageStatus.Draft,
            TextBody = text,
            IsAIGenerated = false,
            SentByAgentId = agentId
        };
        msg.SetCreated(agentId);
        return msg;
    }

    // ── State transitions ────────────────────────────────────
    public void EditDraft(string newText, string? note, UserId editedBy)
    {
        if (Status != MessageStatus.Draft)
            throw new InvalidOperationException("Only Draft messages can be edited.");
        TextBody = newText;
        AgentNote = note;
        SetUpdated(editedBy);
    }

    public void Approve(UserId approvedBy)
    {
        if (Status != MessageStatus.Draft)
            throw new InvalidOperationException("Only Draft messages can be approved.");
        Status = MessageStatus.Approved;
        ApprovedByAgentId = approvedBy;
        ApprovedAt = DateTimeOffset.UtcNow;
        SentByAgentId = approvedBy;
        SetUpdated(approvedBy);
        RaiseDomainEvent(new MessageApprovedEvent(TenantId, Id, ConversationId, PhoneNumber, TextBody ?? ""));
    }

    public void MarkSent(string metaMessageId, UserId sentBy)
    {
        Status = MessageStatus.Sent;
        MetaMessageId = metaMessageId;
        SetUpdated(sentBy);
    }

    public void MarkDelivered()
    {
        Status = MessageStatus.Delivered;
        DeliveredAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
        UpdatedBy = CreatedBy;
    }

    public void MarkRead()
    {
        Status = MessageStatus.Read;
        ReadAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
        UpdatedBy = CreatedBy;
    }

    public void MarkFailed(string errorMessage, UserId updatedBy)
    {
        Status = MessageStatus.Failed;
        ErrorMessage = errorMessage;
        SetUpdated(updatedBy);
    }

    public void Reject(string reason, UserId rejectedBy)
    {
        if (Status != MessageStatus.Draft)
            throw new InvalidOperationException("Only Draft messages can be rejected.");
        Status = MessageStatus.Failed;
        ErrorMessage = $"Rejected: {reason}";
        SetUpdated(rejectedBy);
    }
}
