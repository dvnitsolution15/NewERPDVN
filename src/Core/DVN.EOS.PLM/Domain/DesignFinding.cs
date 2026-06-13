using DVN.EOS.SharedKernel.Domain;

namespace DVN.EOS.PLM.Domain;

/// <summary>
/// A finding (clasp, hook, jump-ring, etc.) attached to a DesignMaster.
/// </summary>
public class DesignFinding : Entity<Guid>
{
    public Guid DesignId { get; internal set; }

    public string FindingType { get; internal set; } = default!;
    public string? Description { get; internal set; }
    public decimal Quantity { get; internal set; }
    public string UOM { get; internal set; } = default!;
    public int Sequence { get; internal set; }

    private DesignFinding() { }

    public static DesignFinding Create(
        Guid designId, string findingType, string? description,
        decimal quantity, string uom, int sequence)
    {
        var f = new DesignFinding();
        f.Id = Guid.NewGuid();
        f.DesignId = designId;
        f.FindingType = findingType;
        f.Description = description;
        f.Quantity = quantity;
        f.UOM = uom;
        f.Sequence = sequence;
        return f;
    }
}

