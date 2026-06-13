namespace DVN.EOS.SharedKernel.ValueObjects;

public record Money
{
    public decimal Amount { get; }
    public string CurrencyCode { get; }

    public Money(decimal amount, string currencyCode)
    {
        if (amount < 0)
            throw new ArgumentException("Money amount cannot be negative.", nameof(amount));
        if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Length != 3)
            throw new ArgumentException("Currency code must be a valid 3-letter ISO 4217 code.", nameof(currencyCode));

        Amount = Math.Round(amount, 4);
        CurrencyCode = currencyCode.ToUpperInvariant();
    }

    public static Money Zero(string currencyCode) => new(0, currencyCode);
    public static Money Of(decimal amount, string currencyCode) => new(amount, currencyCode);

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(Amount + other.Amount, CurrencyCode);
    }

    public Money Subtract(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(Amount - other.Amount, CurrencyCode);
    }

    public Money Multiply(decimal factor) => new(Amount * factor, CurrencyCode);

    public Money ApplyPercentage(decimal percentage) => new(Amount * (percentage / 100m), CurrencyCode);

    public decimal PercentageOf(Money total)
    {
        if (total.Amount == 0) return 0;
        return Math.Round((Amount / total.Amount) * 100m, 4);
    }

    private void EnsureSameCurrency(Money other)
    {
        if (CurrencyCode != other.CurrencyCode)
            throw new InvalidOperationException(
                $"Cannot operate on different currencies: {CurrencyCode} and {other.CurrencyCode}.");
    }

    public override string ToString() => $"{Amount:F4} {CurrencyCode}";
}
