using DVN.EOS.SharedKernel.Domain;

namespace DVN.EOS.PLM.Domain;

public enum DesignReferenceType
{
    ActualRefNo,
    ExclusiveRefNo,
    OldSKURefNo,
    SKUNo
}

public class DesignReference : Entity<Guid>
{
    public Guid DesignId { get; internal set; }
    public DesignReferenceType ReferenceType { get; internal set; }
    public string ReferenceValue { get; internal set; } = default!;

    private DesignReference() { }
}
