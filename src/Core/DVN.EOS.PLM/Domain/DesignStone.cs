using DVN.EOS.SharedKernel.Domain;

namespace DVN.EOS.PLM.Domain;

/// <summary>
/// A stone specification attached to a DesignMaster.
/// Default stone: CZ (StoneId=2), Clarity=Standard (ClarityId=3).
/// </summary>
public class DesignStone : Entity<Guid>
{
    public Guid DesignId { get; internal set; }

    public int StoneId { get; internal set; }
    public string StoneName { get; internal set; } = default!;

    public int ShapeId { get; internal set; }
    public string ShapeName { get; internal set; } = default!;

    public int SizeId { get; internal set; }
    public string SizeName { get; internal set; } = default!;

    public int ColorId { get; internal set; }
    public string ColorName { get; internal set; } = default!;

    public int ClarityId { get; internal set; }
    public string ClarityName { get; internal set; } = default!;

    public decimal Quantity { get; internal set; }
    public bool IsDefault { get; internal set; }
    public int Sequence { get; internal set; }

    private DesignStone() { }

    public static DesignStone Create(
        Guid designId, int stoneId, string stoneName,
        int shapeId, string shapeName,
        int sizeId, string sizeName,
        int colorId, string colorName,
        int clarityId, string clarityName,
        decimal quantity, bool isDefault, int sequence)
    {
        var s = new DesignStone();
        s.Id = Guid.NewGuid();
        s.DesignId = designId;
        s.StoneId = stoneId;
        s.StoneName = stoneName;
        s.ShapeId = shapeId;
        s.ShapeName = shapeName;
        s.SizeId = sizeId;
        s.SizeName = sizeName;
        s.ColorId = colorId;
        s.ColorName = colorName;
        s.ClarityId = clarityId;
        s.ClarityName = clarityName;
        s.Quantity = quantity;
        s.IsDefault = isDefault;
        s.Sequence = sequence;
        return s;
    }
}

