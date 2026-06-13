using DVN.EOS.MetalAccounting.Domain.Events;
using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.SharedKernel.ValueObjects;

namespace DVN.EOS.MetalAccounting.Domain;

public class MetalFixing : AggregateRoot<Guid>
{
    public Guid OrderId { get; private set; }
    public MetalIdentity MetalIdentity { get; private set; } = default!;
    public decimal WeightCommittedGrams { get; private set; }
    public MetalFixingStatus Status { get; private set; }
    public DateOnly? FixingDate { get; private set; }
    public decimal? FixingRatePerGram { get; private set; }
    public string? FixingCurrency { get; private set; }
    public decimal? FixedMetalCost { get; private set; }
    public decimal? ImpactOnOrderCost { get; private set; }
    public UserId? FixedBy { get; private set; }
    public DateTimeOffset? FixedAt { get; private set; }

    private MetalFixing() { }

    public static MetalFixing Create(
        TenantId tenantId,
        Guid orderId,
        MetalIdentity metalIdentity,
        decimal weightCommittedGrams,
        UserId createdBy)
    {
        var fixing = new MetalFixing
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OrderId = orderId,
            MetalIdentity = metalIdentity,
            WeightCommittedGrams = Math.Round(weightCommittedGrams, 4),
            Status = MetalFixingStatus.Unfixed
        };
        fixing.SetCreated(createdBy);
        return fixing;
    }

    public void Fix(
        DateOnly fixingDate,
        decimal fixingRatePerGram,
        string fixingCurrency,
        decimal? previousEstimatedCost,
        UserId fixedBy)
    {
        if (Status != MetalFixingStatus.Unfixed)
            throw new InvalidOperationException("Metal fixing has already been confirmed.");

        FixingDate = fixingDate;
        FixingRatePerGram = fixingRatePerGram;
        FixingCurrency = fixingCurrency;
        FixedMetalCost = Math.Round(WeightCommittedGrams * fixingRatePerGram, 4);
        ImpactOnOrderCost = previousEstimatedCost.HasValue
            ? FixedMetalCost - previousEstimatedCost.Value : null;
        Status = MetalFixingStatus.Fixed;
        FixedBy = fixedBy;
        FixedAt = DateTimeOffset.UtcNow;
        SetUpdated(fixedBy);

        RaiseDomainEvent(new MetalFixingConfirmedEvent(TenantId, Id, OrderId, fixingRatePerGram));
    }
}

public enum MetalFixingStatus { Unfixed, Fixed }
