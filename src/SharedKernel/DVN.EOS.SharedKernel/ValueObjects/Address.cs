namespace DVN.EOS.SharedKernel.ValueObjects;

public record Address(
    string Line1,
    string? Line2,
    string City,
    string? State,
    string PostalCode,
    string Country)
{
    public string FullAddress =>
        string.Join(", ", new[] { Line1, Line2, City, State, PostalCode, Country }
            .Where(s => !string.IsNullOrWhiteSpace(s)));
}
