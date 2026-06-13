using DVN.EOS.Finance.Domain;
using DVN.EOS.MES.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Api.Controllers;

[Route("api/v1/intelligence")]
public class IntelligenceController(
    EosDbContext db,
    ICurrentUserService currentUser) : BaseApiController
{
    [HttpGet("dashboard")]
    [RequirePermission(PermissionCodes.Intelligence.DashboardView)]
    public async Task<IActionResult> GetDashboard(CancellationToken ct = default)
    {
        var tenantId = currentUser.TenantId;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthStart = new DateOnly(today.Year, today.Month, 1);

        // Parallel load all KPIs
        var activePO = await db.ProductionOrders
            .CountAsync(o => o.TenantId == tenantId && !o.IsDeleted &&
                            o.Status != ProductionOrderStatus.Completed &&
                            o.Status != ProductionOrderStatus.Cancelled, ct);

        var delayedPO = await db.ProductionOrders
            .CountAsync(o => o.TenantId == tenantId && !o.IsDeleted &&
                            o.TargetEndDate.HasValue && o.TargetEndDate < today &&
                            o.Status != ProductionOrderStatus.Completed &&
                            o.Status != ProductionOrderStatus.Cancelled, ct);

        var mtdOrders = await db.SalesOrders
            .Where(o => o.TenantId == tenantId && !o.IsDeleted && o.OrderDate >= monthStart)
            .Select(o => new { o.TotalValue, OrderId = o.Id })
            .ToListAsync(ct);

        var arOverdue = await db.CustomerInvoices
            .Where(i => i.TenantId == tenantId && !i.IsDeleted && i.Status == InvoiceStatus.Overdue)
            .SumAsync(i => (decimal?)(i.TotalAmount - i.PaidAmount), ct) ?? 0;

        var arOverdueCount = await db.CustomerInvoices
            .CountAsync(i => i.TenantId == tenantId && !i.IsDeleted && i.Status == InvoiceStatus.Overdue, ct);

        var openComplaints = await db.Complaints
            .CountAsync(c => c.TenantId == tenantId && !c.IsDeleted &&
                            c.Status != DVN.EOS.CustomerRelations.Domain.ComplaintStatus.ClosedResolved &&
                            c.Status != DVN.EOS.CustomerRelations.Domain.ComplaintStatus.ClosedNoAction, ct);

        var shipmentsInTransit = await db.Shipments
            .CountAsync(s => s.TenantId == tenantId && !s.IsDeleted &&
                            (s.Status == DVN.EOS.Shipping.Domain.ShipmentStatus.InTransit ||
                             s.Status == DVN.EOS.Shipping.Domain.ShipmentStatus.Collected ||
                             s.Status == DVN.EOS.Shipping.Domain.ShipmentStatus.OutForDelivery), ct);

        var metalBalances = await db.MetalLedgerEntries
            .Where(e => e.TenantId == tenantId)
            .GroupBy(e => new { e.MetalType, e.Karat })
            .Select(g => new
            {
                MetalType = g.Key.MetalType.ToString(),
                Karat = g.Key.Karat,
                Balance = g.Sum(e =>
                    (e.MovementType == DVN.EOS.MetalAccounting.Domain.MetalMovementType.Receipt ||
                     e.MovementType == DVN.EOS.MetalAccounting.Domain.MetalMovementType.Return ||
                     e.MovementType == DVN.EOS.MetalAccounting.Domain.MetalMovementType.Recovery ||
                     e.MovementType == DVN.EOS.MetalAccounting.Domain.MetalMovementType.AdjustmentCredit)
                    ? e.PureWeightGrams : -e.PureWeightGrams)
            })
            .ToListAsync(ct);

        var activeRFQs = await db.RFQs
            .CountAsync(r => r.TenantId == tenantId && !r.IsDeleted &&
                            r.Status != DVN.EOS.Commercial.Domain.RFQStatus.Won &&
                            r.Status != DVN.EOS.Commercial.Domain.RFQStatus.Lost &&
                            r.Status != DVN.EOS.Commercial.Domain.RFQStatus.NoBid &&
                            r.Status != DVN.EOS.Commercial.Domain.RFQStatus.Cancelled, ct);

        return ApiOk(new
        {
            Sales = new
            {
                MTDOrderCount = mtdOrders.Count,
                MTDRevenue = mtdOrders.Sum(o => o.TotalValue),
                ActiveRFQCount = activeRFQs
            },
            Production = new
            {
                ActiveProductionOrders = activePO,
                DelayedOrders = delayedPO
            },
            Finance = new
            {
                AROverdue = arOverdue,
                AROverdueCount = arOverdueCount
            },
            CRM = new
            {
                OpenComplaints = openComplaints,
                ShipmentsInTransit = shipmentsInTransit
            },
            MetalBalances = metalBalances,
            GeneratedAt = DateTimeOffset.UtcNow
        });
    }

    [HttpGet("kpis")]
    [RequirePermission(PermissionCodes.Intelligence.KPIView)]
    public async Task<IActionResult> GetKPIs(CancellationToken ct = default)
    {
        var snapshots = await db.KPISnapshots
            .Where(k => k.TenantId == currentUser.TenantId)
            .OrderByDescending(k => k.SnapshotAt)
            .GroupBy(k => k.KPICode)
            .Select(g => g.OrderByDescending(x => x.SnapshotAt).First())
            .ToListAsync(ct);
        return ApiOk(snapshots.Select(s => new { s.KPICode, s.KPIName, s.Value, s.PreviousValue, s.ChangePercent, s.TrendDirection, s.StatusColor, s.SnapshotAt }));
    }

    [HttpGet("alerts")]
    [RequirePermission(PermissionCodes.Intelligence.AlertsView)]
    public async Task<IActionResult> GetAlerts(CancellationToken ct = default)
    {
        var alerts = new List<object>();
        var tenantId = currentUser.TenantId;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        // Negative metal balances
        var negativeMetals = await db.MetalLedgerEntries
            .Where(e => e.TenantId == tenantId)
            .GroupBy(e => new { e.MetalType, e.Karat })
            .Select(g => new
            {
                MetalType = g.Key.MetalType.ToString(),
                Karat = g.Key.Karat,
                Balance = g.Sum(e =>
                    (e.MovementType == DVN.EOS.MetalAccounting.Domain.MetalMovementType.Receipt ||
                     e.MovementType == DVN.EOS.MetalAccounting.Domain.MetalMovementType.Return ||
                     e.MovementType == DVN.EOS.MetalAccounting.Domain.MetalMovementType.Recovery)
                    ? e.PureWeightGrams : -e.PureWeightGrams)
            })
            .Where(x => x.Balance < 0)
            .ToListAsync(ct);

        foreach (var m in negativeMetals)
            alerts.Add(new { Severity = "Critical", Code = "NEGATIVE_METAL", Message = $"Negative {m.MetalType} {m.Karat}‰ balance: {m.Balance:F4}g", Value = m.Balance });

        // Overdue production
        var delayed = await db.ProductionOrders.CountAsync(o =>
            o.TenantId == tenantId && !o.IsDeleted &&
            o.TargetEndDate.HasValue && o.TargetEndDate < today &&
            o.Status != ProductionOrderStatus.Completed &&
            o.Status != ProductionOrderStatus.Cancelled, ct);
        if (delayed > 0)
            alerts.Add(new { Severity = "Warning", Code = "PRODUCTION_DELAYED", Message = $"{delayed} production order(s) past target delivery date.", Value = delayed });

        // Overdue CAPAs
        var overdueCAPAs = await db.CAPAs.CountAsync(c =>
            c.TenantId == tenantId &&
            c.Status != DVN.EOS.Quality.Domain.CAPAStatus.Closed &&
            c.TargetDate < today, ct);
        if (overdueCAPAs > 0)
            alerts.Add(new { Severity = "Warning", Code = "CAPA_OVERDUE", Message = $"{overdueCAPAs} CAPA(s) past target date.", Value = overdueCAPAs });

        // NDA expiring
        var ndaExpiring = await db.Customers.CountAsync(c =>
            c.TenantId == tenantId && c.NDASigned && c.NDAExpiryDate.HasValue &&
            c.NDAExpiryDate <= today.AddDays(30) && !c.IsDeleted, ct);
        if (ndaExpiring > 0)
            alerts.Add(new { Severity = "Info", Code = "NDA_EXPIRING", Message = $"{ndaExpiring} customer NDA(s) expire within 30 days.", Value = ndaExpiring });

        return ApiOk(alerts);
    }

    [HttpGet("analytics/sales")]
    [RequirePermission(PermissionCodes.Intelligence.AnalyticsView)]
    public async Task<IActionResult> GetSalesAnalytics(
        [FromQuery] int months = 12, CancellationToken ct = default)
    {
        var from = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-months));
        var monthly = await db.SalesOrders
            .Where(o => o.TenantId == currentUser.TenantId && !o.IsDeleted && o.OrderDate >= from)
            .GroupBy(o => new { o.OrderDate.Year, o.OrderDate.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Revenue = g.Sum(o => o.TotalValue), OrderCount = g.Count() })
            .OrderBy(x => x.Year).ThenBy(x => x.Month)
            .ToListAsync(ct);

        var topCustomers = await db.SalesOrders
            .Where(o => o.TenantId == currentUser.TenantId && !o.IsDeleted && o.OrderDate >= from)
            .GroupBy(o => o.CustomerId)
            .Select(g => new { CustomerId = g.Key, Revenue = g.Sum(o => o.TotalValue), Orders = g.Count() })
            .OrderByDescending(x => x.Revenue)
            .Take(10).ToListAsync(ct);

        return ApiOk(new { MonthlyRevenue = monthly, TopCustomers = topCustomers });
    }

    [HttpGet("analytics/production")]
    [RequirePermission(PermissionCodes.Intelligence.AnalyticsView)]
    public async Task<IActionResult> GetProductionAnalytics(CancellationToken ct = default)
    {
        var stats = await db.ProductionOrders
            .Where(o => o.TenantId == currentUser.TenantId && !o.IsDeleted)
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count(), TotalQty = g.Sum(o => o.Quantity) })
            .ToListAsync(ct);

        var efficiency = await db.JobCards
            .Where(j => j.TenantId == currentUser.TenantId && j.ActualTimeMinutes.HasValue && j.StandardTimeMinutes > 0)
            .AverageAsync(j => (double?)j.ActualTimeMinutes / j.StandardTimeMinutes * 100, ct);

        return ApiOk(new { StatusBreakdown = stats, AvgEfficiencyPct = Math.Round(efficiency ?? 0, 1) });
    }
}
