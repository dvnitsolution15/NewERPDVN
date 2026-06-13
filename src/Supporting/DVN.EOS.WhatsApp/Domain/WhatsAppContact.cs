using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.WhatsApp.Domain;

public enum ContactStatus { Active, Blocked, Unsubscribed }

public class WhatsAppContact : AggregateRoot<Guid>
{
    public string PhoneNumber { get; private set; } = default!;  // E.164 format: +971501234567
    public string? DisplayName { get; private set; }
    public string? ProfileName { get; private set; }
    public Guid? LinkedCustomerId { get; private set; }
    public ContactStatus Status { get; private set; }
    public string? Notes { get; private set; }
    public bool IsOptedIn { get; private set; }
    public DateTimeOffset? OptInAt { get; private set; }
    public DateTimeOffset LastSeenAt { get; private set; }
    public int TotalMessagesReceived { get; private set; }
    public int TotalMessagesSent { get; private set; }

    private WhatsAppContact() { }

    public static WhatsAppContact Create(
        TenantId tenantId,
        string phoneNumber,
        string? profileName,
        UserId createdBy)
    {
        var contact = new WhatsAppContact
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            PhoneNumber = phoneNumber.Trim(),
            ProfileName = profileName,
            DisplayName = profileName,
            Status = ContactStatus.Active,
            IsOptedIn = true,
            LastSeenAt = DateTimeOffset.UtcNow
        };
        contact.SetCreated(createdBy);
        return contact;
    }

    public void UpdateProfile(string? displayName, string? profileName, UserId updatedBy)
    {
        DisplayName = displayName ?? profileName;
        ProfileName = profileName;
        SetUpdated(updatedBy);
    }

    public void LinkToCustomer(Guid customerId, UserId updatedBy)
    {
        LinkedCustomerId = customerId;
        SetUpdated(updatedBy);
    }

    public void RecordMessageReceived() => TotalMessagesReceived++;
    public void RecordMessageSent() => TotalMessagesSent++;
    public void UpdateLastSeen() => LastSeenAt = DateTimeOffset.UtcNow;

    public void Block(UserId updatedBy)
    {
        Status = ContactStatus.Blocked;
        SetUpdated(updatedBy);
    }

    public void Unblock(UserId updatedBy)
    {
        Status = ContactStatus.Active;
        SetUpdated(updatedBy);
    }
}
