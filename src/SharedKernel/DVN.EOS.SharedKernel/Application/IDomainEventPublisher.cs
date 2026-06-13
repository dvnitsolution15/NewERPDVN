using DVN.EOS.SharedKernel.Domain;

namespace DVN.EOS.SharedKernel.Application;

public interface IDomainEventPublisher
{
    Task PublishAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken ct = default);
}
