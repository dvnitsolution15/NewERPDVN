using DVN.EOS.Quality.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.Web.Api.Models;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Api.Controllers;

[Route("api/v1/quality")]
public class QualityController(
    EosDbContext db,
    ICurrentUserService currentUser) : BaseApiController
{
    // ── Inspections ───────────────────────────────────────────
    [HttpGet("inspections")]
    [RequirePermission(PermissionCodes.Quality.IQCView)]
    public async Task<IActionResult> GetInspections(
        [FromQuery] string? type = null,
        [FromQuery] string? result = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        CancellationToken ct = default)
    {
        var q = db.QualityInspections.Include(i => i.Defects)
            .Where(i => i.TenantId == currentUser.TenantId);
        if (!string.IsNullOrWhiteSpace(type))
            q = q.Where(i => i.InspectionType.ToString() == type);
        if (!string.IsNullOrWhiteSpace(result))
            q = q.Where(i => i.OverallResult.ToString() == result);

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(i => i.InspectionDate)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        return PagedOk(new DVN.EOS.SharedKernel.Application.PagedResult<object>(
            items.Select(i => (object)new
            {
                i.Id,
                i.InspectionType,
                i.GRNId,
                i.JobCardId,
                i.ProductionOrderId,
                i.InspectorId,
                i.InspectionDate,
                i.TotalPiecesInspected,
                i.OverallResult,
                i.CertificateDocumentId,
                DefectCount = i.Defects.Sum(d => d.DefectCount)
            }).ToList(),
            page, pageSize, total));
    }

    [HttpGet("iqc/queue")]
    [RequirePermission(PermissionCodes.Quality.IQCView)]
    public async Task<IActionResult> GetIQCQueue(CancellationToken ct = default)
    {
        var queue = new List<object>(); // GRN IQC queue - requires procurement GRN entities
        return ApiOk(queue);
    }

    [HttpGet("final-qc/queue")]
    [RequirePermission(PermissionCodes.Quality.FinalQCView)]
    public async Task<IActionResult> GetFinalQCQueue(CancellationToken ct = default)
    {
        var queue = await db.ProductionOrders
            .Where(o => o.TenantId == currentUser.TenantId &&
                       o.Status == DVN.EOS.MES.Domain.ProductionOrderStatus.AwaitingQC)
            .Select(o => new { o.Id, o.PONumber, o.SalesOrderId, o.Quantity, o.TargetEndDate })
            .OrderBy(o => o.TargetEndDate)
            .Take(50).ToListAsync(ct);
        return ApiOk(queue);
    }

    [HttpGet("defects")]
    [RequirePermission(PermissionCodes.Quality.DefectsView)]
    public async Task<IActionResult> GetDefects(CancellationToken ct = default)
    {
        var defects = await db.DefectMaster
            .Where(d => d.TenantId == currentUser.TenantId && d.IsActive && !d.IsDeleted)
            .OrderBy(d => d.Category).ThenBy(d => d.DefectCode)
            .Select(d => new { d.Id, d.DefectCode, d.DefectName, d.Category, d.Severity, d.IsActive })
            .ToListAsync(ct);
        return ApiOk(defects);
    }

    [HttpPost("defects")]
    [RequirePermission(PermissionCodes.Quality.DefectsConfigure)]
    public async Task<IActionResult> CreateDefect([FromBody] CreateDefectRequest req, CancellationToken ct = default)
    {
        if (!Enum.TryParse<DefectSeverity>(req.Severity, out var severity))
            return ApiBusinessError($"Invalid severity: {req.Severity}");

        var defect = DefectMaster.Create(currentUser.TenantId, req.Code, req.Name,
            req.Category, severity, currentUser.UserId);
        db.DefectMaster.Add(defect);
        await db.SaveChangesAsync(ct);
        return ApiCreated(new { defect.Id, defect.DefectCode, defect.DefectName, defect.Category, defect.Severity });
    }

    [HttpGet("capas")]
    [RequirePermission(PermissionCodes.Quality.CAPAView)]
    public async Task<IActionResult> GetCAPAs(
        [FromQuery] string? status = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        CancellationToken ct = default)
    {
        var q = db.CAPAs.Where(c => c.TenantId == currentUser.TenantId);
        if (!string.IsNullOrWhiteSpace(status))
            q = q.Where(c => c.Status.ToString() == status);
        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(c => c.TargetDate)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new { c.Id, c.CAPANumber, c.DefectType, c.OriginStage, c.OwnerId, c.TargetDate, c.Status, c.ClosedAt })
            .ToListAsync(ct);
        return PagedOk(new DVN.EOS.SharedKernel.Application.PagedResult<object>(
            items.Cast<object>().ToList(), page, pageSize, total));
    }

    [HttpPost("capas/{id:guid}/close")]
    [RequirePermission(PermissionCodes.Quality.CAPAClose)]
    public async Task<IActionResult> CloseCAPA(Guid id, [FromBody] CloseCAPARequest req, CancellationToken ct = default)
    {
        var capa = await db.CAPAs.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == currentUser.TenantId, ct);
        if (capa is null) return ApiNotFound("CAPA", id);
        capa.Close(req.Evidence, currentUser.UserId);
        await db.SaveChangesAsync(ct);
        return ApiOk(new { capa.Id, capa.Status, capa.ClosedAt });
    }

    [HttpGet("analytics/first-pass-yield")]
    [RequirePermission(PermissionCodes.Quality.AnalyticsView)]
    public async Task<IActionResult> GetFPY([FromQuery] DateTimeOffset? fromDate = null, CancellationToken ct = default)
    {
        var from = fromDate ?? DateTimeOffset.UtcNow.AddMonths(-1);
        var total = await db.QualityInspections
            .CountAsync(i => i.TenantId == currentUser.TenantId &&
                            i.InspectionType == InspectionType.Final &&
                            (DateOnly)DateOnly.FromDateTime(i.CreatedAt.DateTime) >= DateOnly.FromDateTime(from.DateTime), ct);
        var passed = await db.QualityInspections
            .CountAsync(i => i.TenantId == currentUser.TenantId &&
                            i.InspectionType == InspectionType.Final &&
                            i.OverallResult == InspectionResult.Pass &&
                            (DateOnly)DateOnly.FromDateTime(i.CreatedAt.DateTime) >= DateOnly.FromDateTime(from.DateTime), ct);
        var fpy = total > 0 ? Math.Round((decimal)passed / total * 100, 2) : 0;
        return ApiOk(new { TotalInspections = total, PassedFirstTime = passed, FPYPercent = fpy });
    }
}

public record CreateDefectRequest(string Code, string Name, string Category, string Severity);
public record CloseCAPARequest(string Evidence);
