using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.Workflow.Domain;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Api.Controllers;

[Route("api/v1/workflow")]
public class WorkflowController(EosDbContext db, ICurrentUserService currentUser) : BaseApiController
{
    [HttpGet("my-approvals")]
    [RequirePermission(PermissionCodes.Shipping.ShipmentsView)] // accessible to all auth users
    public async Task<IActionResult> GetMyApprovals(CancellationToken ct = default)
    {
        // Return running workflow instances where the current user could act
        var instances = await db.WorkflowInstances
            .Where(w => w.TenantId == currentUser.TenantId && w.Status == "Running")
            .Select(w => new { w.Id, w.DefinitionId, w.EntityType, w.EntityId, w.Status, w.CurrentStepSequence, w.InitiatedAt })
            .OrderBy(w => w.InitiatedAt)
            .Take(50).ToListAsync(ct);
        return ApiOk(instances);
    }

    [HttpGet("instances")]
    [RequirePermission(PermissionCodes.Shipping.ShipmentsView)]
    public async Task<IActionResult> GetInstances(
        [FromQuery] string? entityType = null, [FromQuery] string? status = null,
        [FromQuery] int page = 1, CancellationToken ct = default)
    {
        var q = db.WorkflowInstances.Where(w => w.TenantId == currentUser.TenantId);
        if (!string.IsNullOrWhiteSpace(entityType)) q = q.Where(w => w.EntityType == entityType);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(w => w.Status == status);

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(w => w.InitiatedAt)
            .Skip((page - 1) * 25).Take(25)
            .Select(w => new { w.Id, w.EntityType, w.EntityId, w.Status, w.CurrentStepSequence, w.InitiatedBy, w.InitiatedAt, w.CompletedAt, w.FinalDecision })
            .ToListAsync(ct);

        return PagedOk(new PagedResult<object>(items.Cast<object>().ToList(), page, 25, total));
    }

    [HttpGet("definitions")]
    [RequirePermission(PermissionCodes.Shipping.ShipmentsView)]
    public async Task<IActionResult> GetDefinitions(CancellationToken ct = default)
    {
        var defs = await db.WorkflowDefinitions
            .Where(d => d.TenantId == currentUser.TenantId && d.IsActive && !d.IsDeleted)
            .Select(d => new { d.Id, d.WorkflowCode, d.WorkflowName, d.EntityType, d.Version, d.IsCurrent })
            .OrderBy(d => d.WorkflowName)
            .ToListAsync(ct);
        return ApiOk(defs);
    }

    [HttpPost("instances/{id:guid}/approve")]
    [RequirePermission(PermissionCodes.Shipping.ShipmentsView)]
    public async Task<IActionResult> ApproveStep(Guid id, [FromBody] WorkflowDecisionRequest req, CancellationToken ct = default)
    {
        var instance = await db.WorkflowInstances
            .FirstOrDefaultAsync(w => w.Id == id && w.TenantId == currentUser.TenantId, ct);
        if (instance is null) return ApiNotFound("WorkflowInstance", id);
        instance.Complete("Approved", currentUser.UserId);
        await db.SaveChangesAsync(ct);
        return ApiOk(new { instance.Id, instance.Status, instance.FinalDecision });
    }

    [HttpPost("instances/{id:guid}/reject")]
    [RequirePermission(PermissionCodes.Shipping.ShipmentsView)]
    public async Task<IActionResult> RejectStep(Guid id, [FromBody] WorkflowDecisionRequest req, CancellationToken ct = default)
    {
        var instance = await db.WorkflowInstances
            .FirstOrDefaultAsync(w => w.Id == id && w.TenantId == currentUser.TenantId, ct);
        if (instance is null) return ApiNotFound("WorkflowInstance", id);
        instance.Complete("Rejected", currentUser.UserId);
        await db.SaveChangesAsync(ct);
        return ApiOk(new { instance.Id, instance.Status, instance.FinalDecision });
    }
}

public record WorkflowDecisionRequest(string? Comment);
