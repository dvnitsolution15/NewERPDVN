using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Platform.Domain;

public class ExchangeRate : Entity<Guid>
{
    public TenantId TenantId { get; private set; } = default!;
    public string FromCurrency { get; private set; } = default!;
    public string ToCurrency { get; private set; } = default!;
    public decimal Rate { get; private set; }
    public string Source { get; private set; } = "Manual";
    public DateOnly RateDate { get; private set; }
    public DateTimeOffset FetchedAt { get; private set; }
    public bool IsActive { get; private set; }

    private ExchangeRate() { }

    public static ExchangeRate Create(
        TenantId tenantId,
        string from,
        string to,
        decimal rate,
        DateOnly rateDate,
        string source = "Manual")
    {
        if (rate <= 0) throw new ArgumentException("Exchange rate must be positive.", nameof(rate));
        return new ExchangeRate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FromCurrency = from.ToUpperInvariant(),
            ToCurrency = to.ToUpperInvariant(),
            Rate = Math.Round(rate, 6),
            RateDate = rateDate,
            Source = source,
            FetchedAt = DateTimeOffset.UtcNow,
            IsActive = true
        };
    }

    public decimal Convert(decimal amount) => Math.Round(amount * Rate, 4);
}
