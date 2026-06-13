using DVN.EOS.Commercial.Application;
using DVN.EOS.Commercial.Application.DTOs;
using DVN.EOS.Commercial.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Repositories;

public class RFQRepository(EosDbContext db) : IRFQRepository
{
    public async Task<RFQ?> GetByIdAsync(Guid id, TenantId tenantId, CancellationToken ct = default) =>
        await db.RFQs
            .Include(r => r.NegotiationRounds)
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId && !r.IsDeleted, ct);

    public async Task<PagedResult<RFQListItemDto>> GetRFQsAsync(
        TenantId tenantId, int page, int pageSize, string? search,
        string? status, Guid? assignedTo, Guid? customerId, CancellationToken ct = default)
    {
        var q = db.RFQs.Where(r => r.TenantId == tenantId && !r.IsDeleted);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(r => r.Title.Contains(search) || r.RFQNumber.Contains(search));
        if (!string.IsNullOrWhiteSpace(status))
            q = q.Where(r => r.Status.ToString() == status);
        if (assignedTo.HasValue)
            q = q.Where(r => r.AssignedTo == new DVN.EOS.SharedKernel.Primitives.UserId(assignedTo.Value));
        if (customerId.HasValue) q = q.Where(r => r.CustomerId == customerId.Value);

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new RFQListItemDto(
                r.Id, r.RFQNumber, r.ProspectName,
                r.Source, r.Title, r.Status.ToString(),
                null, r.CreatedAt,
                (int)(DateTimeOffset.UtcNow - r.UpdatedAt).TotalDays))
            .ToListAsync(ct);

        return new PagedResult<RFQListItemDto>(items, page, pageSize, total);
    }

    public async Task<RFQDto?> GetDetailAsync(Guid rfqId, TenantId tenantId, CancellationToken ct = default)
    {
        var r = await db.RFQs.Include(x => x.NegotiationRounds)
            .FirstOrDefaultAsync(x => x.Id == rfqId && x.TenantId == tenantId && !x.IsDeleted, ct);

        if (r is null) return null;
        return new RFQDto(r.Id, r.RFQNumber, r.CustomerId, r.ProspectName, r.Source, r.Title,
            r.Description, r.ProductCategory, r.QuantityRequired, r.TargetPrice, r.TargetCurrency,
            r.RequiredByDate, r.AssignedTo?.Value, r.CostingId, r.QuotationId, r.PIId, r.SalesOrderId,
            r.Status.ToString(), r.CreatedAt, r.NegotiationRounds.Count);
    }

    public async Task SaveAsync(RFQ aggregate, CancellationToken ct = default)
    {
        var entry = db.Entry(aggregate);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            db.RFQs.Add(aggregate);
        await db.SaveChangesAsync(ct);
        aggregate.ClearDomainEvents();
    }
}

public class QuotationRepository(EosDbContext db) : IQuotationRepository
{
    public async Task<Quotation?> GetByIdAsync(Guid id, TenantId tenantId, CancellationToken ct = default) =>
        await db.Quotations.Include(q => q.LineItems)
            .FirstOrDefaultAsync(q => q.Id == id && q.TenantId == tenantId, ct);

    public async Task<PagedResult<QuotationDto>> GetQuotationsAsync(
        TenantId tenantId, int page, int pageSize, string? status, CancellationToken ct = default)
    {
        var q = db.Quotations.Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(x => x.Status.ToString() == status);

        var total = await q.CountAsync(ct);
        var items = await q.Include(x => x.LineItems)
            .OrderByDescending(x => x.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);

        var dtos = items.Select(x => new QuotationDto(
            x.Id, x.QuotationNumber, x.RFQId, x.CustomerId,
            x.QuotationDate, x.ValidUntilDate, x.TotalValue, x.CurrencyCode,
            x.Status.ToString(), x.IsExpired,
            x.LineItems.Select(li => new QuotationLineDto(
                li.Id, li.DesignId, li.ProductDescription, li.MetalSpec, li.StoneSpec,
                li.Quantity, li.UnitPrice, li.TotalPrice, li.CurrencyCode, li.DeliveryDays)).ToList(),
            x.CreatedAt)).ToList();

        return new PagedResult<QuotationDto>(dtos, page, pageSize, total);
    }

    public async Task SaveAsync(Quotation aggregate, CancellationToken ct = default)
    {
        var entry = db.Entry(aggregate);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            db.Quotations.Add(aggregate);
        await db.SaveChangesAsync(ct);
        aggregate.ClearDomainEvents();
    }
}

public class ProformaInvoiceRepository(EosDbContext db) : IProformaInvoiceRepository
{
    public async Task<ProformaInvoice?> GetByIdAsync(Guid id, TenantId tenantId, CancellationToken ct = default) =>
        await db.ProformaInvoices.Include(p => p.LineItems)
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId, ct);

    public async Task<PagedResult<ProformaInvoiceDto>> GetPIsAsync(
        TenantId tenantId, int page, int pageSize, string? status, CancellationToken ct = default)
    {
        var q = db.ProformaInvoices.Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(x => x.Status.ToString() == status);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var dtos = items.Select(x => new ProformaInvoiceDto(
            x.Id, x.PINumber, x.QuotationId, x.CustomerId, x.PIDate, x.ExpiryDate,
            x.TotalValue, x.CurrencyCode, x.Status.ToString(), x.IsExpired, x.CreatedAt)).ToList();
        return new PagedResult<ProformaInvoiceDto>(dtos, page, pageSize, total);
    }

    public async Task SaveAsync(ProformaInvoice aggregate, CancellationToken ct = default)
    {
        var entry = db.Entry(aggregate);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            db.ProformaInvoices.Add(aggregate);
        await db.SaveChangesAsync(ct);
        aggregate.ClearDomainEvents();
    }
}

public class SalesOrderRepository(EosDbContext db) : ISalesOrderRepository
{
    public async Task<SalesOrder?> GetByIdAsync(Guid id, TenantId tenantId, CancellationToken ct = default) =>
        await db.SalesOrders.Include(o => o.LineItems).Include(o => o.Amendments)
            .FirstOrDefaultAsync(o => o.Id == id && o.TenantId == tenantId && !o.IsDeleted, ct);

    public async Task<PagedResult<SalesOrderDto>> GetOrdersAsync(
        TenantId tenantId, int page, int pageSize, string? search,
        string? status, Guid? customerId, string? sortBy, CancellationToken ct = default)
    {
        var q = db.SalesOrders.Where(o => o.TenantId == tenantId && !o.IsDeleted);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(o => o.OrderNumber.Contains(search));
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(o => o.Status.ToString() == status);
        if (customerId.HasValue) q = q.Where(o => o.CustomerId == customerId.Value);

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(o => o.OrderDate).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(o => new SalesOrderDto(
                o.Id, o.OrderNumber, o.CustomerId, o.OrderDate,
                o.RequestedDeliveryDate, o.ConfirmedDeliveryDate, o.ActualDeliveryDate,
                o.TotalValue, o.NetPayable, o.CurrencyCode, o.Status.ToString(),
                db.OrderLineItems.Count(li => li.OrderId == o.Id),
                o.ActualGrossMarginPct, o.CreatedAt))
            .ToListAsync(ct);

        return new PagedResult<SalesOrderDto>(items, page, pageSize, total);
    }

    public async Task<SalesOrderDetailDto?> GetDetailAsync(Guid orderId, TenantId tenantId, CancellationToken ct = default)
    {
        var o = await db.SalesOrders.Include(x => x.LineItems).Include(x => x.Amendments)
            .FirstOrDefaultAsync(x => x.Id == orderId && x.TenantId == tenantId && !x.IsDeleted, ct);
        if (o is null) return null;

        return new SalesOrderDetailDto(
            o.Id, o.OrderNumber, o.CustomerId, o.OrderDate,
            o.RequestedDeliveryDate, o.ConfirmedDeliveryDate, o.ActualDeliveryDate,
            o.TotalValue, o.TaxAmount, o.DiscountAmount, o.NetPayable, o.CurrencyCode,
            o.PaymentTerms, o.SpecialInstructions, o.Status.ToString(),
            o.LineItems.Select(li => new OrderLineDto(
                li.Id, li.DesignId, li.ProductDescription, li.MetalSpec, li.StoneSpec,
                li.Quantity, li.UnitPrice, li.TotalPrice, li.CurrencyCode, li.ProductionStatus)).ToList(),
            o.Amendments.Select(a => new OrderAmendmentDto(
                a.Id, a.AmendmentNumber, a.AmendmentType, a.FieldChanged,
                a.PreviousValue, a.NewValue, a.Reason, a.Status.ToString(), a.RequestedAt)).ToList(),
            o.ActualGrossMarginPct, o.TotalLandedCost, o.CreatedAt);
    }

    public async Task SaveAsync(SalesOrder aggregate, CancellationToken ct = default)
    {
        var entry = db.Entry(aggregate);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            db.SalesOrders.Add(aggregate);
        await db.SaveChangesAsync(ct);
        aggregate.ClearDomainEvents();
    }
}
