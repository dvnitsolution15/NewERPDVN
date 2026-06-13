using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.SharedKernel.ValueObjects;

namespace DVN.EOS.Costing.Domain;

public class CostingVersion : Entity<Guid>
{
    private readonly List<CostComponent> _components = new();

    public Guid CostingId { get; private set; }
    public int VersionNumber { get; private set; }
    public int Quantity { get; private set; }
    public decimal SellingPriceAmount { get; private set; }
    public string SellingCurrency { get; private set; } = default!;
    public decimal TotalCost { get; private set; }
    public decimal GrossMarginAmt { get; private set; }
    public decimal GrossMarginPct { get; private set; }
    public decimal NetMarginAmt { get; private set; }
    public decimal NetMarginPct { get; private set; }
    public MarginStatus MarginStatus { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset SavedAt { get; private set; }
    public UserId SavedBy { get; private set; } = default!;

    // Metal rate used in this version
    public string MetalType { get; private set; } = default!;
    public decimal MetalKarat { get; private set; }
    public decimal MetalSpotRatePerGram { get; private set; }
    public string MetalRateCurrency { get; private set; } = default!;
    public string MetalRateSource { get; private set; } = default!;
    public bool MetalRateIsOverridden { get; private set; }

    public Money SellingPrice => new(SellingPriceAmount, SellingCurrency);

    public IReadOnlyList<CostComponent> Components => _components.AsReadOnly();

    private CostingVersion() { }

    public static CostingVersion Create(
        Guid costingId,
        int versionNumber,
        int quantity,
        Money sellingPrice,
        IEnumerable<CostComponent> components,
        MetalRateSnapshot rateSnapshot,
        decimal targetMarginPct,
        decimal minimumMarginPct,
        UserId savedBy)
    {
        var componentList = components.ToList();
        var totalCost = componentList.Sum(c => c.BaseEquivalentAmount ?? c.TotalAmount);
        var commissions = componentList
            .Where(c => c.ComponentType == ComponentType.Commission)
            .Sum(c => c.BaseEquivalentAmount ?? c.TotalAmount);

        var grossMarginAmt = sellingPrice.Amount - totalCost;
        var grossMarginPct = sellingPrice.Amount == 0 ? 0 :
            Math.Round(grossMarginAmt / sellingPrice.Amount * 100, 4);
        var netMarginAmt = grossMarginAmt - commissions;
        var netMarginPct = sellingPrice.Amount == 0 ? 0 :
            Math.Round(netMarginAmt / sellingPrice.Amount * 100, 4);

        var marginStatus = grossMarginPct >= targetMarginPct ? MarginStatus.Green
            : grossMarginPct >= minimumMarginPct ? MarginStatus.Amber
            : MarginStatus.Red;

        var version = new CostingVersion
        {
            Id = Guid.NewGuid(),
            CostingId = costingId,
            VersionNumber = versionNumber,
            Quantity = quantity,
            SellingPriceAmount = sellingPrice.Amount,
            SellingCurrency = sellingPrice.CurrencyCode,
            TotalCost = Math.Round(totalCost, 4),
            GrossMarginAmt = Math.Round(grossMarginAmt, 4),
            GrossMarginPct = grossMarginPct,
            NetMarginAmt = Math.Round(netMarginAmt, 4),
            NetMarginPct = netMarginPct,
            MarginStatus = marginStatus,
            IsActive = true,
            SavedAt = DateTimeOffset.UtcNow,
            SavedBy = savedBy,
            MetalType = rateSnapshot.MetalType,
            MetalKarat = rateSnapshot.Karat,
            MetalSpotRatePerGram = rateSnapshot.SpotRatePerGram,
            MetalRateCurrency = rateSnapshot.RateCurrency,
            MetalRateSource = rateSnapshot.RateSource,
            MetalRateIsOverridden = rateSnapshot.IsOverridden
        };

        version._components.AddRange(componentList);
        return version;
    }
}

public enum MarginStatus { Green, Amber, Red }
