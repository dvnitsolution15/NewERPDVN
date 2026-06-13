namespace DVN.EOS.SharedKernel.ValueObjects;

public record PureWeight
{
    public decimal GrossWeightGrams { get; }
    public decimal PurityFactor { get; }
    public decimal PureWeightGrams { get; }

    public PureWeight(decimal grossWeightGrams, decimal purityFactor)
    {
        if (grossWeightGrams < 0)
            throw new ArgumentException("Weight cannot be negative.", nameof(grossWeightGrams));
        if (purityFactor is <= 0 or > 1)
            throw new ArgumentException("Purity factor must be between 0.001 and 1.0.", nameof(purityFactor));

        GrossWeightGrams = Math.Round(grossWeightGrams, 4);
        PurityFactor = Math.Round(purityFactor, 6);
        PureWeightGrams = Math.Round(grossWeightGrams * purityFactor, 4);
    }

    public static PureWeight FromMetalIdentity(decimal grossWeightGrams, MetalIdentity identity) =>
        new(grossWeightGrams, identity.PurityFactor);

    public static PureWeight Zero => new(0, 1m);

    public override string ToString() =>
        $"{GrossWeightGrams:F4}g gross / {PureWeightGrams:F4}g pure ({PurityFactor:P2} purity)";
}
