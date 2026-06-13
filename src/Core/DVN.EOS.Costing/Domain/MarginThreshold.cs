using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Costing.Domain;

public class MarginThreshold : Entity<Guid>
{
    public TenantId TenantId { get; private set; } = default!;
    public string? ProductCategory { get; private set; }
    public string? CustomerTier { get; private set; }
    public decimal MinimumMarginPct { get; private set; }
    public decimal TargetMarginPct { get; private set; }
    public decimal AmberThresholdPct { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public UserId UpdatedBy { get; private set; } = default!;

    private MarginThreshold() { }

    public static MarginThreshold Create(
        TenantId tenantId,
        string? productCategory,
        string? customerTier,
        decimal minimumMarginPct,
        decimal targetMarginPct,
        decimal amberThresholdPct,
        UserId updatedBy) =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProductCategory = productCategory,
            CustomerTier = customerTier,
            MinimumMarginPct = minimumMarginPct,
            TargetMarginPct = targetMarginPct,
            AmberThresholdPct = amberThresholdPct,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = updatedBy
        };

    public void Update(decimal minimum, decimal target, decimal amber, UserId updatedBy)
    {
        MinimumMarginPct = minimum;
        TargetMarginPct = target;
        AmberThresholdPct = amber;
        UpdatedAt = DateTimeOffset.UtcNow;
        UpdatedBy = updatedBy;
    }
}
