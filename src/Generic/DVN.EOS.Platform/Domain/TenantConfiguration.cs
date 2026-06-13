using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Platform.Domain;

public class TenantConfiguration : Entity<Guid>
{
    public TenantId TenantId { get; private set; } = default!;
    public string ConfigKey { get; private set; } = default!;
    public string? ConfigValue { get; private set; }
    public string DataType { get; private set; } = "String";
    public string? Module { get; private set; }
    public string? Description { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public UserId UpdatedBy { get; private set; } = default!;

    private TenantConfiguration() { }

    public static TenantConfiguration Create(
        TenantId tenantId,
        string key,
        string? value,
        string dataType,
        string? module,
        UserId updatedBy)
    {
        return new TenantConfiguration
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ConfigKey = key,
            ConfigValue = value,
            DataType = dataType,
            Module = module,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = updatedBy
        };
    }

    public void UpdateValue(string? value, UserId updatedBy)
    {
        ConfigValue = value;
        UpdatedAt = DateTimeOffset.UtcNow;
        UpdatedBy = updatedBy;
    }
}
