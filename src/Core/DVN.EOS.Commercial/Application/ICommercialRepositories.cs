using DVN.EOS.Commercial.Application.DTOs;
using DVN.EOS.Commercial.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Commercial.Application;

public interface IRFQRepository : IRepository<RFQ, Guid>
{
    Task<PagedResult<RFQListItemDto>> GetRFQsAsync(
        TenantId tenantId, int page, int pageSize,
        string? search, string? status, Guid? assignedTo,
        Guid? customerId, CancellationToken ct = default);
    Task<RFQDto?> GetDetailAsync(Guid rfqId, TenantId tenantId, CancellationToken ct = default);
}

public interface IQuotationRepository : IRepository<Quotation, Guid>
{
    Task<PagedResult<QuotationDto>> GetQuotationsAsync(
        TenantId tenantId, int page, int pageSize,
        string? status, CancellationToken ct = default);
}

public interface IProformaInvoiceRepository : IRepository<ProformaInvoice, Guid>
{
    Task<PagedResult<ProformaInvoiceDto>> GetPIsAsync(
        TenantId tenantId, int page, int pageSize,
        string? status, CancellationToken ct = default);
}

public interface ISalesOrderRepository : IRepository<SalesOrder, Guid>
{
    Task<PagedResult<SalesOrderDto>> GetOrdersAsync(
        TenantId tenantId, int page, int pageSize,
        string? search, string? status, Guid? customerId,
        string? sortBy, CancellationToken ct = default);
    Task<SalesOrderDetailDto?> GetDetailAsync(Guid orderId, TenantId tenantId, CancellationToken ct = default);
}
