using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Intelligence.Domain;

public class KPISnapshot : Entity<Guid>
{
    public TenantId TenantId { get; private set; } = default!;
    public string KPICode { get; private set; } = default!;
    public string KPIName { get; private set; } = default!;
    public decimal Value { get; private set; }
    public decimal? PreviousValue { get; private set; }
    public decimal? ChangePercent { get; private set; }
    public string? Unit { get; private set; }
    public string TrendDirection { get; private set; } = "Flat";
    public string StatusColor { get; private set; } = "Green";
    public DateTimeOffset SnapshotAt { get; private set; }

    private KPISnapshot() { }

    public static KPISnapshot Create(TenantId tenantId, string code, string name, decimal value,
        decimal? previousValue, string? unit) =>
        new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, KPICode = code, KPIName = name,
            Value = value, PreviousValue = previousValue, Unit = unit,
            ChangePercent = previousValue.HasValue && previousValue.Value != 0
                ? Math.Round((value - previousValue.Value) / Math.Abs(previousValue.Value) * 100, 2) : null,
            TrendDirection = !previousValue.HasValue ? "Flat"
                : value > previousValue.Value ? "Up" : value < previousValue.Value ? "Down" : "Flat",
            SnapshotAt = DateTimeOffset.UtcNow
        };
}
