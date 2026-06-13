using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.SharedKernel.ValueObjects;

namespace DVN.EOS.Costing.Domain;

public class CostingScenario : Entity<Guid>
{
    public Guid CostingId { get; private set; }
    public string ScenarioName { get; private set; } = default!;
    public string OverrideParametersJson { get; private set; } = default!;
    public decimal ScenarioTotalCost { get; private set; }
    public decimal ScenarioSellingPrice { get; private set; }
    public string ScenarioCurrency { get; private set; } = default!;
    public decimal ScenarioMarginPct { get; private set; }
    public UserId CreatedBy { get; private set; } = default!;
    public DateTimeOffset CreatedAt { get; private set; }

    private CostingScenario() { }

    public static CostingScenario Create(
        Guid costingId,
        string scenarioName,
        string overrideParametersJson,
        Money totalCost,
        Money sellingPrice,
        decimal marginPct,
        UserId createdBy) =>
        new()
        {
            Id = Guid.NewGuid(),
            CostingId = costingId,
            ScenarioName = scenarioName,
            OverrideParametersJson = overrideParametersJson,
            ScenarioTotalCost = totalCost.Amount,
            ScenarioSellingPrice = sellingPrice.Amount,
            ScenarioCurrency = sellingPrice.CurrencyCode,
            ScenarioMarginPct = marginPct,
            CreatedBy = createdBy,
            CreatedAt = DateTimeOffset.UtcNow
        };
}
