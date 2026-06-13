using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Platform.Domain;

public class DocumentSequence : Entity<Guid>
{
    public TenantId TenantId { get; private set; } = default!;
    public string SequenceCode { get; private set; } = default!;
    public string? Prefix { get; private set; }
    public string? Suffix { get; private set; }
    public int CurrentValue { get; private set; }
    public int Padding { get; private set; }
    public bool ResetYearly { get; private set; }
    public bool ResetMonthly { get; private set; }
    public int? LastResetYear { get; private set; }
    public int? LastResetMonth { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private DocumentSequence() { }

    public static DocumentSequence Create(
        TenantId tenantId,
        string sequenceCode,
        string? prefix = null,
        string? suffix = null,
        int padding = 5,
        bool resetYearly = false,
        bool resetMonthly = false)
    {
        return new DocumentSequence
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SequenceCode = sequenceCode.ToUpperInvariant(),
            Prefix = prefix,
            Suffix = suffix,
            CurrentValue = 0,
            Padding = padding,
            ResetYearly = resetYearly,
            ResetMonthly = resetMonthly,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public string GetNext()
    {
        var now = DateTimeOffset.UtcNow;

        if (ResetYearly && LastResetYear != now.Year)
        {
            CurrentValue = 0;
            LastResetYear = now.Year;
        }
        else if (ResetMonthly && (LastResetYear != now.Year || LastResetMonth != now.Month))
        {
            CurrentValue = 0;
            LastResetYear = now.Year;
            LastResetMonth = now.Month;
        }

        CurrentValue++;
        UpdatedAt = now;

        var number = CurrentValue.ToString().PadLeft(Padding, '0');
        return $"{Prefix}{number}{Suffix}";
    }
}
