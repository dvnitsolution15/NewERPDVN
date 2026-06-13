using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.CustomerRelations.Domain;

public enum CustomerTier { Platinum, Gold, Silver, Bronze }
public enum CustomerStatus { Active, Inactive, Prospect, Blocked }

public class Customer : AggregateRoot<Guid>
{
    public string CustomerCode { get; private set; } = default!;
    public string LegalName { get; private set; } = default!;
    public string? TradeName { get; private set; }
    public string? CustomerType { get; private set; }
    public CustomerTier Tier { get; private set; }
    public string? Country { get; private set; }
    public string CurrencyCode { get; private set; } = "USD";
    public string? PaymentTerms { get; private set; }
    public decimal CreditLimit { get; private set; }
    public decimal CreditBalance { get; private set; }
    public bool IsOnCreditHold { get; private set; }
    public string? CreditHoldReason { get; private set; }
    public bool NDASigned { get; private set; }
    public DateOnly? NDAExpiryDate { get; private set; }
    public Guid? NDADocumentId { get; private set; }
    public UserId? AccountManagerId { get; private set; }
    public CustomerStatus Status { get; private set; }
    public string? TaxId { get; private set; }
    public string? Notes { get; private set; }

    private Customer() { }

    public static Customer Create(
        TenantId tenantId, string customerCode, string legalName,
        string currencyCode, CustomerTier tier, UserId? accountManagerId, UserId createdBy)
    {
        var c = new Customer
        {
            Id = Guid.NewGuid(), TenantId = tenantId, CustomerCode = customerCode,
            LegalName = legalName, CurrencyCode = currencyCode, Tier = tier,
            AccountManagerId = accountManagerId, Status = CustomerStatus.Active
        };
        c.SetCreated(createdBy);
        return c;
    }

    public void PlaceCreditHold(string reason, UserId updatedBy)
    {
        IsOnCreditHold = true; CreditHoldReason = reason; SetUpdated(updatedBy);
    }

    public void ReleaseCreditHold(UserId updatedBy)
    {
        IsOnCreditHold = false; CreditHoldReason = null; SetUpdated(updatedBy);
    }

    public void SetCreditLimit(decimal limit, UserId updatedBy)
    {
        CreditLimit = limit; SetUpdated(updatedBy);
    }

    public void UploadNDA(Guid documentId, DateOnly expiryDate, UserId updatedBy)
    {
        NDASigned = true; NDADocumentId = documentId; NDAExpiryDate = expiryDate; SetUpdated(updatedBy);
    }

    public void ChangeTier(CustomerTier tier, UserId updatedBy)
    {
        Tier = tier; SetUpdated(updatedBy);
    }

    public bool CanReceiveDesignFiles => NDASigned &&
        NDAExpiryDate.HasValue && NDAExpiryDate.Value >= DateOnly.FromDateTime(DateTime.UtcNow);
}

public class Complaint : AggregateRoot<Guid>
{
    public string ComplaintNumber { get; private set; } = default!;
    public Guid CustomerId { get; private set; }
    public Guid? OrderId { get; private set; }
    public string Source { get; private set; } = "Internal";
    public string ComplaintType { get; private set; } = default!;
    public string Description { get; private set; } = default!;
    public ComplaintStatus Status { get; private set; }
    public UserId? AssignedTo { get; private set; }
    public string? ResolutionType { get; private set; }
    public string? ResolutionNotes { get; private set; }
    public UserId? ResolvedBy { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }

    private Complaint() { }

    public static Complaint Create(TenantId tenantId, string number, Guid customerId, Guid? orderId,
        string source, string type, string description, UserId createdBy)
    {
        var c = new Complaint
        {
            Id = Guid.NewGuid(), TenantId = tenantId, ComplaintNumber = number,
            CustomerId = customerId, OrderId = orderId, Source = source,
            ComplaintType = type, Description = description, Status = ComplaintStatus.New
        };
        c.SetCreated(createdBy);
        return c;
    }

    public void Assign(UserId assignedTo, UserId assignedBy)
    {
        AssignedTo = assignedTo; Status = ComplaintStatus.UnderInvestigation; SetUpdated(assignedBy);
    }

    public void Resolve(string resolutionType, string notes, UserId resolvedBy)
    {
        ResolutionType = resolutionType; ResolutionNotes = notes;
        ResolvedBy = resolvedBy; ResolvedAt = DateTimeOffset.UtcNow;
        Status = ComplaintStatus.ClosedResolved; SetUpdated(resolvedBy);
    }
}

public enum ComplaintStatus
{
    New, UnderInvestigation, RMAIssued, RootCauseIdentified,
    ResolutionProposed, CustomerReview, ClosedResolved, ClosedNoAction, Escalated
}
