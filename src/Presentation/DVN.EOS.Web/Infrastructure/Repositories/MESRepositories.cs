using DVN.EOS.MES.Application;
using DVN.EOS.MES.Application.DTOs;
using DVN.EOS.MES.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Repositories;

public class ProductionOrderRepository(EosDbContext db) : IProductionOrderRepository
{
    public async Task<ProductionOrder?> GetByIdAsync(Guid id, TenantId tenantId, CancellationToken ct = default) =>
        await db.ProductionOrders
            .FirstOrDefaultAsync(o => o.Id == id && o.TenantId == tenantId && !o.IsDeleted, ct);

    public async Task<ProductionOrder?> GetWithJobCardsAsync(Guid id, TenantId tenantId, CancellationToken ct = default) =>
        await db.ProductionOrders
            .Include(o => o.JobCards).ThenInclude(jc => jc.Employees)
            .Include(o => o.JobCards).ThenInclude(jc => jc.Media)
            .FirstOrDefaultAsync(o => o.Id == id && o.TenantId == tenantId && !o.IsDeleted, ct);

    public async Task<PagedResult<ProductionOrderDto>> GetOrdersAsync(
        TenantId tenantId, int page, int pageSize, string? status, string? sortBy, CancellationToken ct = default)
    {
        var q = db.ProductionOrders.Where(o => o.TenantId == tenantId && !o.IsDeleted);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(o => o.Status.ToString() == status);

        var total = await q.CountAsync(ct);
        var orders = await q.Include(o => o.JobCards)
            .OrderByDescending(o => o.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);

        var dtos = orders.Select(o =>
        {
            var totalStages = o.JobCards.Count(jc => jc.IsMandatory);
            var done = o.JobCards.Count(jc => jc.IsMandatory && jc.Status == JobCardStatus.Completed);
            return new ProductionOrderDto(
                o.Id, o.PONumber, o.SalesOrderId, o.DesignId, o.Quantity,
                o.OutputQuantity, o.RejectQuantity, o.Priority, o.Status.ToString(),
                o.TargetStartDate, o.TargetEndDate, o.ActualStartDate, o.ActualEndDate,
                o.EstimatedCost, o.ActualCostToDate, totalStages, done,
                totalStages == 0 ? 0 : Math.Round((decimal)done / totalStages * 100, 1), o.CreatedAt);
        }).ToList();

        return new PagedResult<ProductionOrderDto>(dtos, page, pageSize, total);
    }

    public async Task<IReadOnlyList<ProductionBoardItemDto>> GetBoardAsync(TenantId tenantId, CancellationToken ct = default)
    {
        var orders = await db.ProductionOrders
            .Include(o => o.JobCards)
            .Where(o => o.TenantId == tenantId && !o.IsDeleted &&
                        o.Status != ProductionOrderStatus.Completed &&
                        o.Status != ProductionOrderStatus.Cancelled)
            .ToListAsync(ct);

        // Sort Urgent→High→Normal→Low, then by target date
        var priorityRank = new Dictionary<string, int>
            { ["Urgent"] = 0, ["High"] = 1, ["Normal"] = 2, ["Low"] = 3 };
        orders = orders
            .OrderBy(o => priorityRank.TryGetValue(o.Priority, out var r) ? r : 99)
            .ThenBy(o => o.TargetEndDate ?? DateOnly.MaxValue)
            .ToList();

        return orders.Select(o =>
        {
            var totalStages = o.JobCards.Count(jc => jc.IsMandatory);
            var done = o.JobCards.Count(jc => jc.IsMandatory && jc.Status == JobCardStatus.Completed);
            var current = o.JobCards.OrderBy(jc => jc.Sequence)
                .FirstOrDefault(jc => jc.Status is JobCardStatus.InProgress or JobCardStatus.Pending);
            var daysOverdue = o.TargetEndDate.HasValue
                ? (int)(DateOnly.FromDateTime(DateTime.UtcNow).DayNumber - o.TargetEndDate.Value.DayNumber)
                : (int?)null;

            return new ProductionBoardItemDto(
                o.Id, o.PONumber, o.SalesOrderId, o.DesignId.ToString(),
                o.Quantity, o.Priority, o.Status.ToString(),
                current?.StageName, current?.Sequence ?? 0, totalStages,
                totalStages == 0 ? 0 : Math.Round((decimal)done / totalStages * 100, 1),
                o.TargetEndDate, daysOverdue > 0 ? daysOverdue : null);
        }).ToList().AsReadOnly();
    }

    public async Task SaveAsync(ProductionOrder aggregate, CancellationToken ct = default)
    {
        var entry = db.Entry(aggregate);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            db.ProductionOrders.Add(aggregate);
        await db.SaveChangesAsync(ct);
        aggregate.ClearDomainEvents();
    }
}

public class RoutingRepository(EosDbContext db) : IRoutingRepository
{
    public async Task<RoutingTemplate?> GetByIdAsync(Guid id, TenantId tenantId, CancellationToken ct = default) =>
        await db.RoutingTemplates.Include(r => r.Stages)
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId && !r.IsDeleted, ct);

    public async Task<RoutingTemplate?> GetCurrentForCategoryAsync(string category, TenantId tenantId, CancellationToken ct = default) =>
        await db.RoutingTemplates.Include(r => r.Stages)
            .FirstOrDefaultAsync(r => r.ProductCategory == category && r.TenantId == tenantId &&
                                      r.IsCurrent && !r.IsDeleted, ct);

    public async Task<PagedResult<RoutingTemplateDto>> GetRoutingsAsync(
        TenantId tenantId, int page, int pageSize, CancellationToken ct = default)
    {
        var q = db.RoutingTemplates.Include(r => r.Stages)
            .Where(r => r.TenantId == tenantId && !r.IsDeleted);
        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(r => r.RoutingCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var dtos = items.Select(r => new RoutingTemplateDto(
            r.Id, r.RoutingCode, r.RoutingName, r.ProductCategory, r.Version, r.IsCurrent,
            r.Stages.OrderBy(s => s.Sequence).Select(s => new RoutingStageDto(
                s.Id, s.StageCode, s.StageName, s.Sequence, s.WorkCenterType,
                s.StandardTimeMinutes, s.IsQCCheckpoint, s.IsMandatory)).ToList())).ToList();
        return new PagedResult<RoutingTemplateDto>(dtos, page, pageSize, total);
    }

    public async Task SaveAsync(RoutingTemplate aggregate, CancellationToken ct = default)
    {
        var entry = db.Entry(aggregate);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            db.RoutingTemplates.Add(aggregate);
        await db.SaveChangesAsync(ct);
        aggregate.ClearDomainEvents();
    }
}
