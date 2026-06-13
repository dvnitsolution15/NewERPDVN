using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Platform.Domain;

public class Tenant : AggregateRoot<Guid>
{
    public string TenantCode { get; private set; } = default!;
    public string LegalName { get; private set; } = default!;
    public string? TradeName { get; private set; }
    public string BaseCurrencyCode { get; private set; } = "USD";
    public string BaseTimezone { get; private set; } = "UTC";
    public string DefaultLanguage { get; private set; } = "en-US";
    public string? LogoBlobUri { get; private set; }
    public string? AddressLine1 { get; private set; }
    public string? City { get; private set; }
    public string? Country { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public string? TaxId { get; private set; }
    public string? GSTNumber { get; private set; }
    public bool IsActive { get; private set; }
    public string LicensePlan { get; private set; } = "ENTERPRISE";
    public DateTimeOffset? LicenseExpiresAt { get; private set; }

    private Tenant() { }

    public static Tenant Create(
        string tenantCode,
        string legalName,
        string baseCurrencyCode,
        string baseTimezone,
        UserId createdBy)
    {
        var tenant = new Tenant
        {
            Id = Guid.NewGuid(),
            TenantId = new TenantId(Guid.NewGuid()),
            TenantCode = tenantCode.Trim().ToUpperInvariant(),
            LegalName = legalName.Trim(),
            BaseCurrencyCode = baseCurrencyCode.ToUpperInvariant(),
            BaseTimezone = baseTimezone,
            IsActive = true
        };
        tenant.SetCreated(createdBy);
        tenant.TenantId = new TenantId(tenant.Id);
        return tenant;
    }

    public void UpdateProfile(
        string? tradeName,
        string? logoUri,
        string? addressLine1,
        string? city,
        string? country,
        string? phone,
        string? email,
        string? taxId,
        string? gstNumber,
        UserId updatedBy)
    {
        TradeName = tradeName;
        LogoBlobUri = logoUri;
        AddressLine1 = addressLine1;
        City = city;
        Country = country;
        Phone = phone;
        Email = email;
        TaxId = taxId;
        GSTNumber = gstNumber;
        SetUpdated(updatedBy);
    }

    public void SetLocalization(string baseCurrency, string timezone, string language, UserId updatedBy)
    {
        BaseCurrencyCode = baseCurrency.ToUpperInvariant();
        BaseTimezone = timezone;
        DefaultLanguage = language;
        SetUpdated(updatedBy);
    }

    public void Deactivate(UserId updatedBy)
    {
        IsActive = false;
        SetUpdated(updatedBy);
    }

    public void Activate(UserId updatedBy)
    {
        IsActive = true;
        SetUpdated(updatedBy);
    }
}
