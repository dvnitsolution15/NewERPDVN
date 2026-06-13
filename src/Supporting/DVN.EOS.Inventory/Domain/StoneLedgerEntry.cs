using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Inventory.Domain;

public enum StoneMovementType
{
    Opening,
    Receipt,
    Issue,
    Return,
    Recovery,
    Loss,
    AdjustmentCredit,
    AdjustmentDebit
}

/// <summary>
/// Append-only stone ledger entry. Never update or delete; corrections via reversing Adjustment entries.
/// 1 carat = 0.2000 g (exact). Grams = Carats × 0.2, stored for audit.
/// </summary>
public class StoneLedgerEntry : Entity<long>
{
    public TenantId TenantId { get; private set; } = default!;

    // Stone identity
    public int StoneId { get; private set; }
    public int ShapeId { get; private set; }
    public int SizeId { get; private set; }
    public int ColorId { get; private set; }
    public int ClarityId { get; private set; }

    public StoneMovementType MovementType { get; private set; }

    // Quantities (always positive; sign determined by MovementType via SignedCarats)
    public int Pieces { get; private set; }
    public decimal Carats { get; private set; }
    /// <summary>Carats × 0.2 — stored for reconciliation. Never recomputed after save.</summary>
    public decimal Grams { get; private set; }

    /// <summary>Signed carats for balance calculation (positive = inflow, negative = outflow).</summary>
    public decimal SignedCarats => MovementType switch
    {
        StoneMovementType.Opening => Carats,
        StoneMovementType.Receipt => Carats,
        StoneMovementType.Return => Carats,
        StoneMovementType.Recovery => Carats,
        StoneMovementType.AdjustmentCredit => Carats,
        StoneMovementType.Issue => -Carats,
        StoneMovementType.Loss => -Carats,
        StoneMovementType.AdjustmentDebit => -Carats,
        _ => 0
    };

    public int SignedPieces => MovementType switch
    {
        StoneMovementType.Opening => Pieces,
        StoneMovementType.Receipt => Pieces,
        StoneMovementType.Return => Pieces,
        StoneMovementType.Recovery => Pieces,
        StoneMovementType.AdjustmentCredit => Pieces,
        StoneMovementType.Issue => -Pieces,
        StoneMovementType.Loss => -Pieces,
        StoneMovementType.AdjustmentDebit => -Pieces,
        _ => 0
    };

    public long? LotId { get; private set; }
    public string ReferenceType { get; private set; } = default!;
    public string? ReferenceId { get; private set; }
    public string? Notes { get; private set; }
    public DateTimeOffset EntryAt { get; private set; }
    public UserId EnteredBy { get; private set; } = default!;

    private StoneLedgerEntry() { }

    public static StoneLedgerEntry Create(
        TenantId tenantId,
        int stoneId, int shapeId, int sizeId, int colorId, int clarityId,
        StoneMovementType movementType,
        int pieces, decimal carats,
        string referenceType, string? referenceId,
        UserId enteredBy,
        long? lotId = null,
        string? notes = null)
    {
        if (pieces < 0) throw new ArgumentOutOfRangeException(nameof(pieces), "Pieces must be non-negative.");
        if (carats < 0) throw new ArgumentOutOfRangeException(nameof(carats), "Carats must be non-negative.");

        return new StoneLedgerEntry
        {
            TenantId = tenantId,
            StoneId = stoneId,
            ShapeId = shapeId,
            SizeId = sizeId,
            ColorId = colorId,
            ClarityId = clarityId,
            MovementType = movementType,
            Pieces = pieces,
            Carats = Math.Round(carats, 4),
            Grams = Math.Round(carats * 0.2m, 4),
            LotId = lotId,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            Notes = notes,
            EntryAt = DateTimeOffset.UtcNow,
            EnteredBy = enteredBy
        };
    }
}
