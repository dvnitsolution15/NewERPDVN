using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Documents.Domain;

public enum DocumentStatus { Draft, PendingApproval, Approved, Rejected, Active, Superseded, Expired, Archived }

public class Document : AggregateRoot<Guid>
{
    public string Title { get; private set; } = default!;
    public string Category { get; private set; } = default!;
    public string? SubCategory { get; private set; }
    public string LinkedEntityType { get; private set; } = default!;
    public Guid LinkedEntityId { get; private set; }
    public string Classification { get; private set; } = "Internal";
    public string? Tags { get; private set; }
    public int CurrentVersionNumber { get; private set; }
    public DocumentStatus Status { get; private set; }
    public DateOnly? ExpiryDate { get; private set; }
    public UserId? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public string? CurrentBlobUri { get; private set; }
    public string? OriginalFileName { get; private set; }

    private Document() { }

    public static Document Create(TenantId tenantId, string title, string category, string? subCategory,
        string linkedEntityType, Guid linkedEntityId, string classification, DateOnly? expiryDate,
        string blobUri, string fileName, UserId createdBy)
    {
        var d = new Document
        {
            Id = Guid.NewGuid(), TenantId = tenantId, Title = title, Category = category,
            SubCategory = subCategory, LinkedEntityType = linkedEntityType, LinkedEntityId = linkedEntityId,
            Classification = classification, ExpiryDate = expiryDate, CurrentVersionNumber = 1,
            Status = DocumentStatus.Draft, CurrentBlobUri = blobUri, OriginalFileName = fileName
        };
        d.SetCreated(createdBy);
        return d;
    }

    public void Approve(UserId approvedBy)
    {
        Status = DocumentStatus.Approved; ApprovedBy = approvedBy; ApprovedAt = DateTimeOffset.UtcNow;
        SetUpdated(approvedBy);
    }

    public void UploadNewVersion(string blobUri, string fileName, UserId uploadedBy)
    {
        CurrentVersionNumber++; CurrentBlobUri = blobUri; OriginalFileName = fileName;
        Status = DocumentStatus.Draft; SetUpdated(uploadedBy);
    }

    public void MarkExpired() { if (Status == DocumentStatus.Active || Status == DocumentStatus.Approved) Status = DocumentStatus.Expired; }
}
