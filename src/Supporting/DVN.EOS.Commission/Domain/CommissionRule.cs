using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Commission.Domain;

public class CommissionRule : AggregateRoot<Guid>
{
    public string RuleName { get; private set; } = default!;
    public string RuleType { get; private set; } = default!;
    public string Basis { get; private set; } = default!;
    public decimal RateOrPct { get; private set; }
    public string? ProductCategory { get; private set; }
    public string? CustomerTier { get; private set; }
    public DateOnly ValidFrom { get; private set; }
    public DateOnly? ValidTo { get; private set; }
    public bool IsActive { get; private set; }

    private CommissionRule() { }

    public static CommissionRule Create(TenantId tenantId, string name, string type, string basis, decimal rate, UserId createdBy)
    {
        var r = new CommissionRule
        {
            Id = Guid.NewGuid(), TenantId = tenantId, RuleName = name,
            RuleType = type, Basis = basis, RateOrPct = rate,
            ValidFrom = DateOnly.FromDateTime(DateTime.UtcNow), IsActive = true
        };
        r.SetCreated(createdBy);
        return r;
    }

    public void Deactivate(UserId updatedBy) { IsActive = false; SetUpdated(updatedBy); }
}
