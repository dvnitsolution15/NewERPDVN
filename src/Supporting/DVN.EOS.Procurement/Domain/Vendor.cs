using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Procurement.Domain;

public enum VendorStatus { Prospect, Active, UnderReview, Suspended, Inactive, Blacklisted }

public class Vendor : AggregateRoot<Guid>
{
    public string VendorCode { get; private set; } = default!;
    public string LegalName { get; private set; } = default!;
    public string? TradeName { get; private set; }
    public string? Category { get; private set; }
    public string? Country { get; private set; }
    public string CurrencyCode { get; private set; } = "USD";
    public string? PaymentTerms { get; private set; }
    public decimal CreditLimit { get; private set; }
    public string? TaxId { get; private set; }
    public bool NDASigned { get; private set; }
    public DateOnly? NDAExpiryDate { get; private set; }
    public decimal QualityScore { get; private set; }
    public decimal DeliveryScore { get; private set; }
    public decimal PriceScore { get; private set; }
    public decimal OverallRating { get; private set; }
    public VendorStatus Status { get; private set; }

    private Vendor() { }

    public static Vendor Create(TenantId tenantId, string code, string legalName, string? category, UserId createdBy)
    {
        var v = new Vendor
        {
            Id = Guid.NewGuid(), TenantId = tenantId, VendorCode = code,
            LegalName = legalName, Category = category, Status = VendorStatus.Prospect
        };
        v.SetCreated(createdBy);
        return v;
    }

    public void Activate(UserId updatedBy) { Status = VendorStatus.Active; SetUpdated(updatedBy); }

    public void Blacklist(UserId approvedBy)
    {
        if (Status == VendorStatus.Blacklisted) throw new InvalidOperationException("Already blacklisted.");
        Status = VendorStatus.Blacklisted; SetUpdated(approvedBy);
    }
}
