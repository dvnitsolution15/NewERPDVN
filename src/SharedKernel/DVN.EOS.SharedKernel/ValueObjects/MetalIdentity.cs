namespace DVN.EOS.SharedKernel.ValueObjects;

public enum MetalType { Gold, Silver, Platinum, Palladium, Other }

public record MetalIdentity
{
    private static readonly HashSet<decimal> ValidKarats = new()
    {
        999.9m, 999m, 958m, 916m, 750m, 585m, 375m, // Gold purities (‰)
        999m, 925m, 800m,                              // Silver fineness (‰)
        950m, 900m, 850m                               // Platinum fineness (‰)
    };

    public MetalType MetalType { get; }
    public decimal Karat { get; }
    public decimal PurityFactor => Math.Round(Karat / 1000m, 6);

    public MetalIdentity(MetalType metalType, decimal karat)
    {
        if (karat <= 0 || karat > 1000)
            throw new ArgumentException("Karat must be between 0.001 and 1000.", nameof(karat));

        MetalType = metalType;
        Karat = karat;
    }

    public static MetalIdentity Gold18K => new(MetalType.Gold, 750);
    public static MetalIdentity Gold22K => new(MetalType.Gold, 916);
    public static MetalIdentity Silver925 => new(MetalType.Silver, 925);
    public static MetalIdentity Platinum950 => new(MetalType.Platinum, 950);

    public decimal ToPureWeight(decimal grossWeightGrams) =>
        Math.Round(grossWeightGrams * PurityFactor, 4);

    public decimal ToGrossWeight(decimal pureWeightGrams) =>
        PurityFactor == 0 ? 0 : Math.Round(pureWeightGrams / PurityFactor, 4);

    public string KaratLabel => MetalType switch
    {
        MetalType.Gold => Karat switch
        {
            999.9m or 999m => "24K",
            958m => "23K",
            916m => "22K",
            750m => "18K",
            585m => "14K",
            375m => "9K",
            _ => $"{Karat}‰"
        },
        MetalType.Silver => $"{Karat} Silver",
        MetalType.Platinum => $"{Karat} Platinum",
        _ => $"{MetalType} {Karat}‰"
    };

    public override string ToString() => $"{MetalType} {KaratLabel} ({Karat}‰)";
}
