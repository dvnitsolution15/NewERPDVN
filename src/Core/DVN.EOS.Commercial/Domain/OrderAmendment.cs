using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Commercial.Domain;

public class OrderAmendment : Entity<Guid>
{
    public Guid OrderId { get; private set; }
    public TenantId TenantId { get; private set; } = default!;
    public int AmendmentNumber { get; private set; }
    public string AmendmentType { get; private set; } = default!;
    public string? FieldChanged { get; private set; }
    public string? PreviousValue { get; private set; }
    public string? NewValue { get; private set; }
    public string Reason { get; private set; } = default!;
    public AmendmentStatus Status { get; private set; }
    public UserId RequestedBy { get; private set; } = default!;
    public DateTimeOffset RequestedAt { get; private set; }
    public UserId? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public string? RejectionReason { get; private set; }

    private OrderAmendment() { }

    public static OrderAmendment Create(
        Guid orderId,
        TenantId tenantId,
        int amendmentNumber,
        string amendmentType,
        string? fieldChanged,
        string? previousValue,
        string? newValue,
        string reason,
        UserId requestedBy) =>
        new()
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            TenantId = tenantId,
            AmendmentNumber = amendmentNumber,
            AmendmentType = amendmentType,
            FieldChanged = fieldChanged,
            PreviousValue = previousValue,
            NewValue = newValue,
            Reason = reason,
            Status = AmendmentStatus.PendingApproval,
            RequestedBy = requestedBy,
            RequestedAt = DateTimeOffset.UtcNow
        };

    public void Approve(UserId approvedBy)
    {
        Status = AmendmentStatus.Approved;
        ApprovedBy = approvedBy;
        ApprovedAt = DateTimeOffset.UtcNow;
    }

    public void Reject(string reason, UserId rejectedBy)
    {
        Status = AmendmentStatus.Rejected;
        RejectionReason = reason;
        ApprovedBy = rejectedBy;
        ApprovedAt = DateTimeOffset.UtcNow;
    }
}

public enum AmendmentStatus { PendingApproval, Approved, Rejected }
