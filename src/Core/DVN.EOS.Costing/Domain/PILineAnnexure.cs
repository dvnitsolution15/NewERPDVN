using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Costing.Domain;

public enum AnnexureComponentType
{
    Metal,
    Stone,
    Labor,
    MasterDevelopment,
    Making,
    Shipping,
    Overhead,
    Other
}

/// <summary>
/// Per-PI-line, per-component cost breakdown (the "annexure" behind each Proforma Invoice line).
/// IncludedInCeiling=true for Metal and Stone only — Labor, MasterDev, Making, Shipping, Margin are excluded.
/// CostCeiling = SUM(TotalCostPerPc) WHERE IncludedInCeiling = true.
/// </summary>
public class PILineAnnexure : Entity<Guid>
{
    public TenantId TenantId { get; private set; } = default!;

    // FK to sales.PILines (int PK)
    public int PILineId { get; private set; }
    // Also store PIId for easy parent-level queries
    public int PIId { get; private set; }

    public AnnexureComponentType ComponentType { get; private set; }
    public string Description { get; private set; } = default!;

    // Metal-specific (for ComponentType.Metal)
    public decimal? GrossWeightGrams { get; private set; }
    public decimal? FinenessPpM { get; private set; }
    public decimal? PureWeightGrams { get; private set; }

    // Stone-specific (for ComponentType.Stone)
    public int? Pieces { get; private set; }
    public decimal? WeightCarats { get; private set; }

    // Cost
    public decimal UnitCost { get; private set; }
    public string CostUnit { get; private set; } = "PerPiece";
    public string CostCurrency { get; private set; } = "USD";
    public decimal TotalCostPerPc { get; private set; }

    // Line quantity (from PI line)
    public int Quantity { get; private set; }
    public decimal TotalCostForLine { get; private set; }

    // Rate lock
    public Guid? MetalRateSnapshotId { get; private set; }

    /// <summary>
    /// True for Metal and Stone components.
    /// False for Labor, MasterDev, Making, Shipping, Overhead — excluded from cost ceiling.
    /// </summary>
    public bool IncludedInCeiling { get; private set; }

    public DateTimeOffset LockedAt { get; private set; }
    public UserId LockedBy { get; private set; } = default!;

    private PILineAnnexure() { }

    public static PILineAnnexure Create(
        TenantId tenantId, int piId, int piLineId,
        AnnexureComponentType componentType, string description,
        decimal unitCost, string costUnit, string costCurrency, int quantity,
        UserId lockedBy,
        decimal? grossWeightGrams = null, decimal? finenessPpM = null, decimal? pureWeightGrams = null,
        int? pieces = null, decimal? weightCarats = null,
        Guid? metalRateSnapshotId = null)
    {
        bool inCeiling = componentType is AnnexureComponentType.Metal or AnnexureComponentType.Stone;

        var totalCostPerPc = costUnit switch
        {
            "PerGram" => unitCost * (pureWeightGrams ?? grossWeightGrams ?? 0m),
            "PerCarat" => unitCost * (weightCarats ?? 0m),
            _ => unitCost
        };

        return new PILineAnnexure
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            PIId = piId,
            PILineId = piLineId,
            ComponentType = componentType,
            Description = description,
            GrossWeightGrams = grossWeightGrams,
            FinenessPpM = finenessPpM,
            PureWeightGrams = pureWeightGrams,
            Pieces = pieces,
            WeightCarats = weightCarats,
            UnitCost = unitCost,
            CostUnit = costUnit,
            CostCurrency = costCurrency,
            TotalCostPerPc = Math.Round(totalCostPerPc, 4),
            Quantity = quantity,
            TotalCostForLine = Math.Round(totalCostPerPc * quantity, 4),
            MetalRateSnapshotId = metalRateSnapshotId,
            IncludedInCeiling = inCeiling,
            LockedAt = DateTimeOffset.UtcNow,
            LockedBy = lockedBy
        };
    }

    /// <summary>Sum of ceiling components for one PI line = the cost ceiling per piece.</summary>
    public static decimal ComputeCeilingPerPc(IEnumerable<PILineAnnexure> lineComponents)
        => lineComponents.Where(c => c.IncludedInCeiling).Sum(c => c.TotalCostPerPc);
}
