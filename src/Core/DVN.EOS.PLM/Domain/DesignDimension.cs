using DVN.EOS.SharedKernel.Domain;

namespace DVN.EOS.PLM.Domain;

public enum DesignDimensionType
{
    Ring,
    Earring,
    Bracelet,
    Bangle,
    Necklace,
    Pendant,
    Chain,
    Anklet,
    Cufflink,
    Rossaries,
    Tanmania,
    IndianTraditional,
    Vessel,
    Spacer,
    JewelrySets,
    Findings,
    BangleBracelet
}

/// <summary>
/// Physical dimensions for a DesignMaster - covers all 17 jewellery category types.
/// UOM defaults to "mm".
/// </summary>
public class DesignDimension : Entity<Guid>
{
    public Guid DesignId { get; internal set; }
    public DesignDimensionType DimensionType { get; internal set; }

    /// <summary>Ring size e.g. "7", "US 7", "N" etc.</summary>
    public string? Size { get; internal set; }

    public decimal? Width { get; internal set; }
    public decimal? Height { get; internal set; }
    public decimal? Thickness { get; internal set; }
    public decimal? Length { get; internal set; }
    public decimal? InnerDiameter { get; internal set; }
    public decimal? OuterDiameter { get; internal set; }

    public string UOM { get; internal set; } = "mm";

    private DesignDimension() { }

    public static DesignDimension Create(
        Guid designId, DesignDimensionType dimensionType,
        string? size, decimal? width, decimal? height, decimal? thickness,
        decimal? length, decimal? innerDiameter, decimal? outerDiameter)
    {
        var d = new DesignDimension();
        d.Id = Guid.NewGuid();
        d.DesignId = designId;
        d.DimensionType = dimensionType;
        d.Size = size;
        d.Width = width;
        d.Height = height;
        d.Thickness = thickness;
        d.Length = length;
        d.InnerDiameter = innerDiameter;
        d.OuterDiameter = outerDiameter;
        d.UOM = "mm";
        return d;
    }

    public void Update(
        DesignDimensionType dimensionType,
        string? size,
        decimal? width, decimal? height, decimal? thickness,
        decimal? length, decimal? innerDiameter, decimal? outerDiameter)
    {
        DimensionType = dimensionType;
        Size = size;
        Width = width;
        Height = height;
        Thickness = thickness;
        Length = length;
        InnerDiameter = innerDiameter;
        OuterDiameter = outerDiameter;
    }
}

