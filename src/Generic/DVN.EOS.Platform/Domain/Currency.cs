using DVN.EOS.SharedKernel.Domain;

namespace DVN.EOS.Platform.Domain;

public class Currency : Entity<Guid>
{
    public string CurrencyCode { get; private set; } = default!;
    public string CurrencyName { get; private set; } = default!;
    public string? Symbol { get; private set; }
    public int DecimalPlaces { get; private set; }
    public bool IsActive { get; private set; }

    private Currency() { }

    public static Currency Create(string code, string name, string? symbol = null, int decimalPlaces = 2) =>
        new()
        {
            Id = Guid.NewGuid(),
            CurrencyCode = code.ToUpperInvariant(),
            CurrencyName = name,
            Symbol = symbol,
            DecimalPlaces = decimalPlaces,
            IsActive = true
        };
}
