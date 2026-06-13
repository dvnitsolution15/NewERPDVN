using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.SharedKernel.Domain;

public interface IRepository<TAggregateRoot, TId>
    where TAggregateRoot : AggregateRoot<TId>
    where TId : notnull
{
    Task<TAggregateRoot?> GetByIdAsync(TId id, TenantId tenantId, CancellationToken ct = default);
    Task SaveAsync(TAggregateRoot aggregate, CancellationToken ct = default);
}
