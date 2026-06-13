using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.WhatsApp.Domain.Events;

public record IncomingMessageReceivedEvent(
    TenantId TenantId,
    Guid MessageId,
    Guid ConversationId,
    Guid ContactId,
    string PhoneNumber,
    string MessagePreview) : DomainEvent(TenantId);

public record MessageApprovedEvent(
    TenantId TenantId,
    Guid MessageId,
    Guid ConversationId,
    string PhoneNumber,
    string MessageText) : DomainEvent(TenantId);

public record MessageSentEvent(
    TenantId TenantId,
    Guid MessageId,
    string MetaMessageId,
    string PhoneNumber) : DomainEvent(TenantId);

public record MessageFailedEvent(
    TenantId TenantId,
    Guid MessageId,
    string PhoneNumber,
    string ErrorMessage) : DomainEvent(TenantId);

public record ConversationEscalatedEvent(
    TenantId TenantId,
    Guid ConversationId,
    string PhoneNumber,
    string Reason) : DomainEvent(TenantId);

public record AIReplyGeneratedEvent(
    TenantId TenantId,
    Guid MessageId,
    Guid ConversationId,
    string PhoneNumber,
    string AIReply) : DomainEvent(TenantId);
