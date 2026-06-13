using DVN.EOS.Costing.Application.Commands;
using DVN.EOS.Costing.Application.Queries;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Middleware;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Api.Controllers;

[Route("api/v1/costing")]
public class CostingApiController(IMediator mediator, EosDbContext db, ICurrentUserService currentUser) : BaseApiController
{
    [HttpGet("costings")]
    [RequirePermission(PermissionCodes.Costing.CostingsView)]
    public async Task<IActionResult> GetCostings(
        [FromQuery] string? status = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        CancellationToken ct = default)
    {
        var q = db.Costings.Where(c => c.TenantId == currentUser.TenantId && !c.IsDeleted);
        if (!string.IsNullOrWhiteSpace(status))
            q = q.Where(c => c.Status.ToString() == status);

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new { c.Id, c.CostingNumber, c.RFQId, c.DesignId, c.CurrentVersionNumber, c.Status, c.CreatedAt })
            .ToListAsync(ct);

        return PagedOk(new PagedResult<object>(items.Cast<object>().ToList(), page, pageSize, total));
    }

    [HttpGet("costings/{id:guid}")]
    [RequirePermission(PermissionCodes.Costing.CostingsView)]
    public async Task<IActionResult> GetCosting(Guid id, CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetCostingByIdQuery(id), ct);
        return result.IsSuccess ? ApiOk(result.Value) : FromResult(result);
    }

    [HttpPost("costings")]
    [RequirePermission(PermissionCodes.Costing.CostingsCreate)]
    public async Task<IActionResult> CreateCosting([FromBody] CreateCostingCommand cmd, CancellationToken ct = default)
    {
        var result = await mediator.Send(cmd, ct);
        return result.IsSuccess ? ApiCreated(result.Value) : FromResult(result);
    }

    [HttpPost("costings/{id:guid}/save-version")]
    [RequirePermission(PermissionCodes.Costing.CostingsEdit)]
    public async Task<IActionResult> SaveVersion(Guid id, [FromBody] SaveCostingVersionCommand cmd, CancellationToken ct = default)
    {
        var result = await mediator.Send(cmd with { CostingId = id }, ct);
        return result.IsSuccess ? ApiOk(result.Value) : FromResult(result);
    }

    [HttpPost("costings/{id:guid}/submit")]
    [RequirePermission(PermissionCodes.Costing.CostingsEdit)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken ct = default)
    {
        var result = await mediator.Send(new SubmitCostingCommand(id), ct);
        return result.IsSuccess ? ApiNoContent() : FromResult(result);
    }

    [HttpPost("costings/{id:guid}/approve")]
    [RequirePermission(PermissionCodes.Costing.CostingsApprove)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct = default)
    {
        var result = await mediator.Send(new ApproveCostingCommand(id), ct);
        return result.IsSuccess ? ApiOk(result.Value) : FromResult(result);
    }

    [HttpPost("costings/{id:guid}/reject")]
    [RequirePermission(PermissionCodes.Costing.CostingsReject)]
    public async Task<IActionResult> Reject(Guid id, [FromBody] RejectRequest body, CancellationToken ct = default)
    {
        var result = await mediator.Send(new RejectCostingCommand(id, body.Reason), ct);
        return result.IsSuccess ? ApiNoContent() : FromResult(result);
    }

    [HttpGet("metal-rates/current")]
    [RequirePermission(PermissionCodes.Costing.RatesView)]
    public async Task<IActionResult> GetCurrentRates(CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetMetalRatesQuery(), ct);
        return result.IsSuccess ? ApiOk(result.Value) : FromResult(result);
    }

    [HttpPost("metal-rates/override")]
    [RequirePermission(PermissionCodes.Costing.RatesOverride)]
    public async Task<IActionResult> OverrideRate([FromBody] OverrideRateRequest req, CancellationToken ct = default)
    {
        if (!Enum.TryParse<DVN.EOS.SharedKernel.ValueObjects.MetalType>(req.MetalType, true, out var metalType))
            return ApiBusinessError($"Unknown metal type: {req.MetalType}");

        var snapshot = DVN.EOS.Costing.Domain.MetalRateSnapshot.CreateOverride(
            currentUser.TenantId, req.MetalType, req.Karat, req.OverrideRate,
            req.Currency, req.Reason, currentUser.UserId);

        db.MetalRateSnapshots.Add(snapshot);
        await db.SaveChangesAsync(ct);
        return ApiOk(new { snapshot.Id, snapshot.SpotRatePerGram, snapshot.IsOverridden });
    }

    [HttpGet("margin-thresholds")]
    [RequirePermission(PermissionCodes.Costing.RatesView)]
    public async Task<IActionResult> GetMarginThresholds(CancellationToken ct = default)
    {
        var thresholds = await db.MarginThresholds
            .Where(t => t.TenantId == currentUser.TenantId)
            .Select(t => new { t.Id, t.ProductCategory, t.CustomerTier, t.MinimumMarginPct, t.TargetMarginPct, t.UpdatedAt })
            .ToListAsync(ct);
        return ApiOk(thresholds);
    }
}

public record OverrideRateRequest(string MetalType, decimal Karat, decimal OverrideRate, string Currency, string Reason);
