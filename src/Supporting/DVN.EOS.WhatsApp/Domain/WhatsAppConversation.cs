using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.WhatsApp.Domain;

public enum ConversationStatus { Open, Resolved, Pending, Escalated }
public enum ConversationTag { None, Sales, Support, Urgent, Complaints, Returns, General }

public class WhatsAppConversation : AggregateRoot<Guid>
{
    public Guid ContactId { get; private set; }
    public string PhoneNumber { get; private set; } = default!;
    public ConversationStatus Status { get; private set; }
    public ConversationTag Tag { get; private set; }
    public UserId? AssignedAgentId { get; private set; }
    public string? Subject { get; private set; }
    public int UnreadCount { get; private set; }
    public DateTimeOffset LastMessageAt { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }
    public UserId? ResolvedBy { get; private set; }
    public string? ResolutionNote { get; private set; }
    public bool IsWithin24HourWindow { get; private set; }
    public DateTimeOffset? WindowExpiresAt { get; private set; }

    private WhatsAppConversation() { }

    public static WhatsAppConversation Create(
        TenantId tenantId,
        Guid contactId,
        string phoneNumber,
        UserId createdBy)
    {
        var conv = new WhatsAppConversation
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ContactId = contactId,
            PhoneNumber = phoneNumber,
            Status = ConversationStatus.Open,
            Tag = ConversationTag.General,
            UnreadCount = 1,
            LastMessageAt = DateTimeOffset.UtcNow,
            IsWithin24HourWindow = true,
            WindowExpiresAt = DateTimeOffset.UtcNow.AddHours(24)
        };
        conv.SetCreated(createdBy);
        return conv;
    }

    public void MessageReceived()
    {
        UnreadCount++;
        LastMessageAt = DateTimeOffset.UtcNow;
        // Reset 24-hour window on every incoming message
        IsWithin24HourWindow = true;
        WindowExpiresAt = DateTimeOffset.UtcNow.AddHours(24);
        if (Status == ConversationStatus.Resolved)
            Status = ConversationStatus.Open;
    }

    public void MessageSent()
    {
        LastMessageAt = DateTimeOffset.UtcNow;
    }

    public void MarkRead() => UnreadCount = 0;

    public void AssignAgent(UserId agentId, UserId assignedBy)
    {
        AssignedAgentId = agentId;
        SetUpdated(assignedBy);
    }

    public void SetTag(ConversationTag tag, UserId updatedBy)
    {
        Tag = tag;
        SetUpdated(updatedBy);
    }

    public void Resolve(string? note, UserId resolvedBy)
    {
        Status = ConversationStatus.Resolved;
        ResolvedAt = DateTimeOffset.UtcNow;
        ResolvedBy = resolvedBy;
        ResolutionNote = note;
        SetUpdated(resolvedBy);
    }

    public void Reopen(UserId reopenedBy)
    {
        Status = ConversationStatus.Open;
        ResolvedAt = null;
        ResolvedBy = null;
        SetUpdated(reopenedBy);
    }

    public void Escalate(UserId escalatedBy)
    {
        Status = ConversationStatus.Escalated;
        Tag = ConversationTag.Urgent;
        SetUpdated(escalatedBy);
    }

    public void CheckWindowExpiry()
    {
        if (WindowExpiresAt.HasValue && DateTimeOffset.UtcNow > WindowExpiresAt.Value)
        {
            IsWithin24HourWindow = false;
        }
    }
}
