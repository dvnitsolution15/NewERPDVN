using DVN.EOS.MetalAccounting.Application.DTOs;
using DVN.EOS.MetalAccounting.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.SharedKernel.ValueObjects;

namespace DVN.EOS.MetalAccounting.Application;

public interface IMetalLedgerRepository : IRepository<MetalLedger, Guid>
{
    Task<MetalLedger?> GetByMetalIdentityAsync(MetalIdentity identity, TenantId tenantId, CancellationToken ct = default);
    Task<MetalLedger> GetOrCreateAsync(MetalIdentity identity, TenantId tenantId, UserId createdBy, CancellationToken ct = default);
    Task<List<MetalBalanceDto>> GetAllBalancesAsync(TenantId tenantId, CancellationToken ct = default);
    Task<PagedResult<MetalLedgerEntryDto>> GetEntriesAsync(
        TenantId tenantId, string? metalType, decimal? karat,
        string? movementType, DateTimeOffset? fromDate, DateTimeOffset? toDate,
        int page, int pageSize, CancellationToken ct = default);
    Task<MetalAuditReportDto> GetAuditReportAsync(
        TenantId tenantId, string metalType, decimal karat,
        DateTimeOffset fromDate, DateTimeOffset toDate, CancellationToken ct = default);
}

public interface IMetalFixingRepository : IRepository<MetalFixing, Guid>
{
    Task<List<MetalFixingDto>> GetUnfixedAsync(TenantId tenantId, CancellationToken ct = default);
    Task<List<MetalFixingDto>> GetByOrderAsync(Guid orderId, TenantId tenantId, CancellationToken ct = default);
}
