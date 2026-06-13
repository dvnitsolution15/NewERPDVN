using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.SharedKernel.Domain;

public abstract record DomainEvent(TenantId TenantId) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
