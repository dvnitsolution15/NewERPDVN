using CostingAggregate = DVN.EOS.Costing.Domain.Costing;
using DVN.EOS.Costing.Application;
using DVN.EOS.Costing.Domain;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Repositories;

public class CostingRepository(EosDbContext db) : ICostingRepository
{
    public async Task<CostingAggregate?> GetByIdAsync(Guid id, TenantId tenantId, CancellationToken ct = default) =>
        await db.Costings
            .Include(c => c.Versions).ThenInclude(v => v.Components)
            .Include(c => c.Scenarios)
            .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId && !c.IsDeleted, ct);

    public async Task<CostingAggregate?> GetByRFQAsync(Guid rfqId, TenantId tenantId, CancellationToken ct = default) =>
        await db.Costings
            .Include(c => c.Versions).ThenInclude(v => v.Components)
            .FirstOrDefaultAsync(c => c.RFQId == rfqId && c.TenantId == tenantId && !c.IsDeleted, ct);

    public async Task<List<MetalRateSnapshot>> GetCurrentRatesAsync(TenantId tenantId, CancellationToken ct = default) =>
        await db.MetalRateSnapshots
            .Where(r => r.TenantId == tenantId && r.IsActive)
            .GroupBy(r => new { r.MetalType, r.Karat })
            .Select(g => g.OrderByDescending(r => r.SnapshotAt).First())
            .ToListAsync(ct);

    public async Task SaveAsync(CostingAggregate aggregate, CancellationToken ct = default)
    {
        var entry = db.Entry(aggregate);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            db.Costings.Add(aggregate);
        await db.SaveChangesAsync(ct);
        aggregate.ClearDomainEvents();
    }
}