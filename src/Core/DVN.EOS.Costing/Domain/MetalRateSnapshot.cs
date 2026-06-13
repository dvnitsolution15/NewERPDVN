using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Costing.Domain;

public class MetalRateSnapshot : Entity<Guid>
{
    public TenantId TenantId { get; private set; } = default!;
    public string MetalType { get; private set; } = default!;
    public decimal Karat { get; private set; }
    public decimal SpotRatePerGram { get; private set; }
    public string RateCurrency { get; private set; } = default!;
    public string RateSource { get; private set; } = "Live";
    public bool IsOverridden { get; private set; }
    public string? OverrideReason { get; private set; }
    public UserId? OverriddenBy { get; private set; }
    public DateTimeOffset SnapshotAt { get; private set; }
    public bool IsActive { get; private set; }

    private MetalRateSnapshot() { }

    public static MetalRateSnapshot CreateFromFeed(
        TenantId tenantId,
        string metalType,
        decimal karat,
        decimal spotRatePerGram,
        string rateCurrency) =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            MetalType = metalType,
            Karat = karat,
            SpotRatePerGram = Math.Round(spotRatePerGram, 6),
            RateCurrency = rateCurrency,
            RateSource = "Live",
            IsOverridden = false,
            SnapshotAt = DateTimeOffset.UtcNow,
            IsActive = true
        };

    public static MetalRateSnapshot CreateOverride(
        TenantId tenantId,
        string metalType,
        decimal karat,
        decimal overrideRate,
        string rateCurrency,
        string reason,
        UserId overriddenBy) =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            MetalType = metalType,
            Karat = karat,
            SpotRatePerGram = Math.Round(overrideRate, 6),
            RateCurrency = rateCurrency,
            RateSource = "Manual",
            IsOverridden = true,
            OverrideReason = reason,
            OverriddenBy = overriddenBy,
            SnapshotAt = DateTimeOffset.UtcNow,
            IsActive = true
        };

    public void Deactivate() => IsActive = false;
}
