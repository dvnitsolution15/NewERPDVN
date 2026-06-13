using CostingAggregate = DVN.EOS.Costing.Domain.Costing;
using DVN.EOS.Costing.Domain;
using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Costing.Application;

public interface ICostingRepository : IRepository<CostingAggregate, Guid>
{
    Task<CostingAggregate?> GetByRFQAsync(Guid rfqId, TenantId tenantId, CancellationToken ct = default);
    Task<List<MetalRateSnapshot>> GetCurrentRatesAsync(TenantId tenantId, CancellationToken ct = default);
}

public interface IMetalRateSnapshotRepository
{
    Task<MetalRateSnapshot?> GetCurrentAsync(string metalType, decimal karat, TenantId tenantId, CancellationToken ct = default);
    Task SaveAsync(MetalRateSnapshot snapshot, CancellationToken ct = default);
}