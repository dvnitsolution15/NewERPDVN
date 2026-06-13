using DVN.EOS.SharedKernel.Domain;

namespace DVN.EOS.PLM.Domain;

/// <summary>
/// A metal specification attached to a DesignMaster.
/// MetalWeight = WaxWeight x MetalChartValue (calculated at costing time).
/// </summary>
public class DesignMetal : Entity<Guid>
{
    public Guid DesignId { get; internal set; }

    public int MetalId { get; internal set; }
    public string MetalName { get; internal set; } = default!;

    public int KaratId { get; internal set; }
    public string KaratName { get; internal set; } = default!;

    public int ToneId { get; internal set; }
    public string ToneName { get; internal set; } = default!;

    public bool IsDefault { get; internal set; }
    public int Sequence { get; internal set; }

    private DesignMetal() { }

    public static DesignMetal Create(
        Guid designId, int metalId, string metalName,
        int karatId, string karatName,
        int toneId, string toneName,
        bool isDefault, int sequence)
    {
        var m = new DesignMetal();
        m.Id = Guid.NewGuid();
        m.DesignId = designId;
        m.MetalId = metalId;
        m.MetalName = metalName;
        m.KaratId = karatId;
        m.KaratName = karatName;
        m.ToneId = toneId;
        m.ToneName = toneName;
        m.IsDefault = isDefault;
        m.Sequence = sequence;
        return m;
    }
}

