using DVN.EOS.MES.Application.DTOs;
using DVN.EOS.MES.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.MES.Application;

public interface IProductionOrderRepository : IRepository<ProductionOrder, Guid>
{
    Task<PagedResult<ProductionOrderDto>> GetOrdersAsync(
        TenantId tenantId, int page, int pageSize,
        string? status, string? sortBy, CancellationToken ct = default);

    Task<IReadOnlyList<ProductionBoardItemDto>> GetBoardAsync(TenantId tenantId, CancellationToken ct = default);

    Task<ProductionOrder?> GetWithJobCardsAsync(Guid id, TenantId tenantId, CancellationToken ct = default);
}

public interface IRoutingRepository : IRepository<RoutingTemplate, Guid>
{
    Task<RoutingTemplate?> GetCurrentForCategoryAsync(string productCategory, TenantId tenantId, CancellationToken ct = default);
    Task<PagedResult<RoutingTemplateDto>> GetRoutingsAsync(TenantId tenantId, int page, int pageSize, CancellationToken ct = default);
}
