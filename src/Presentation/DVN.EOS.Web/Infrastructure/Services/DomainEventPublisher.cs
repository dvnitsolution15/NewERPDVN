using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Domain;
using MediatR;

namespace DVN.EOS.Web.Infrastructure.Services;

public class DomainEventPublisher(IMediator mediator) : IDomainEventPublisher
{
    public async Task PublishAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken ct = default)
    {
        foreach (var domainEvent in domainEvents)
            await mediator.Publish(domainEvent, ct);
    }
}
