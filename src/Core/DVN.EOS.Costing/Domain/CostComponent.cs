using DVN.EOS.SharedKernel.Domain;

namespace DVN.EOS.Costing.Domain;

public class CostComponent : Entity<Guid>
{
    public Guid VersionId { get; private set; }
    public ComponentType ComponentType { get; private set; }
    public string Description { get; private set; } = default!;
    public decimal? Quantity { get; private set; }
    public string? UOM { get; private set; }
    public decimal? UnitRate { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string CurrencyCode { get; private set; } = default!;
    public decimal? BaseEquivalentAmount { get; private set; }
    public decimal? ExchangeRateUsed { get; private set; }
    public string? Notes { get; private set; }
    public int Sequence { get; private set; }

    private CostComponent() { }

    public static CostComponent Create(
        Guid versionId,
        ComponentType componentType,
        string description,
        decimal? quantity,
        string? uom,
        decimal? unitRate,
        decimal totalAmount,
        string currencyCode,
        decimal? baseEquivalentAmount,
        decimal? exchangeRate,
        string? notes,
        int sequence) =>
        new()
        {
            Id = Guid.NewGuid(),
            VersionId = versionId,
            ComponentType = componentType,
            Description = description,
            Quantity = quantity,
            UOM = uom,
            UnitRate = unitRate,
            TotalAmount = totalAmount,
            CurrencyCode = currencyCode,
            BaseEquivalentAmount = baseEquivalentAmount,
            ExchangeRateUsed = exchangeRate,
            Notes = notes,
            Sequence = sequence
        };
}

public enum ComponentType
{
    Metal,
    Alloy,
    Stone,
    Labor,
    Machine,
    MoldAmortization,
    Plating,
    Lacquer,
    Packaging,
    Freight,
    Insurance,
    Customs,
    Brokerage,
    Commission,
    Overhead,
    Other
}
