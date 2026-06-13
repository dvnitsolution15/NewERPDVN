using DVN.EOS.MES.Application;
using DVN.EOS.MES.Application.Commands;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.Web.Middleware;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DVN.EOS.Web.Api.Controllers;

[Route("api/v1/mes")]
public class MESController(IMediator mediator,
    IProductionOrderRepository productionRepo,
    IRoutingRepository routingRepo,
    DVN.EOS.SharedKernel.Application.ICurrentUserService currentUser) : BaseApiController
{
    // ── Production Orders ────────────────────────────────────
    [HttpGet("production-orders")]
    [RequirePermission(PermissionCodes.MES.OrdersView)]
    public async Task<IActionResult> GetProductionOrders(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        [FromQuery] string? status = null, [FromQuery] string? sortBy = null,
        CancellationToken ct = default)
    {
        var result = await productionRepo.GetOrdersAsync(currentUser.TenantId, page, pageSize, status, sortBy, ct);
        return PagedOk(result);
    }

    [HttpGet("production-orders/board")]
    [RequirePermission(PermissionCodes.MES.OrdersView)]
    public async Task<IActionResult> GetProductionBoard(CancellationToken ct = default)
    {
        var result = await productionRepo.GetBoardAsync(currentUser.TenantId, ct);
        return ApiOk(result);
    }

    [HttpPost("production-orders")]
    [RequirePermission(PermissionCodes.MES.OrdersCreate)]
    public async Task<IActionResult> CreateProductionOrder([FromBody] CreateProductionOrderCommand cmd, CancellationToken ct = default)
    {
        var result = await mediator.Send(cmd, ct);
        return result.IsSuccess ? ApiCreated(result.Value) : FromResult(result);
    }

    [HttpPost("production-orders/{id:guid}/cancel")]
    [RequirePermission(PermissionCodes.MES.OrdersCancel)]
    public async Task<IActionResult> CancelProductionOrder(Guid id, [FromBody] RejectRequest body, CancellationToken ct = default)
    {
        var result = await mediator.Send(new CancelProductionOrderCommand(id, body.Reason), ct);
        return result.IsSuccess ? ApiNoContent() : FromResult(result);
    }

    // ── Job Cards ────────────────────────────────────────────
    [HttpPost("production-orders/{orderId:guid}/job-cards/{jcId:guid}/start")]
    [RequirePermission(PermissionCodes.MES.JobCardsStart)]
    public async Task<IActionResult> StartJobCard(Guid orderId, Guid jcId, [FromBody] StartJobCardRequest body, CancellationToken ct = default)
    {
        var result = await mediator.Send(new StartJobCardCommand(orderId, jcId, body.WorkstationId, body.MachineId, body.EmployeeIds), ct);
        return result.IsSuccess ? ApiOk(result.Value) : FromResult(result);
    }

    [HttpPost("production-orders/{orderId:guid}/job-cards/{jcId:guid}/complete")]
    [RequirePermission(PermissionCodes.MES.JobCardsComplete)]
    public async Task<IActionResult> CompleteJobCard(Guid orderId, Guid jcId, [FromBody] CompleteJobCardRequest body, CancellationToken ct = default)
    {
        var result = await mediator.Send(new CompleteJobCardCommand(
            orderId, jcId, body.OutputQuantity, body.RejectQuantity, body.ReworkQuantity,
            body.LaborCost, body.MachineCost), ct);
        return result.IsSuccess ? ApiOk(result.Value) : FromResult(result);
    }

    [HttpPost("production-orders/{orderId:guid}/job-cards/{jcId:guid}/issue-material")]
    [RequirePermission(PermissionCodes.MES.JobCardsIssueMaterial)]
    public async Task<IActionResult> IssueMaterial(Guid orderId, Guid jcId, [FromBody] IssueMaterialCommand cmd, CancellationToken ct = default)
    {
        var result = await mediator.Send(cmd with { ProductionOrderId = orderId, JobCardId = jcId }, ct);
        return result.IsSuccess ? ApiNoContent() : FromResult(result);
    }

    // ── Routings ─────────────────────────────────────────────
    [HttpGet("routings")]
    [RequirePermission(PermissionCodes.MES.RoutingsView)]
    public async Task<IActionResult> GetRoutings(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
    {
        var result = await routingRepo.GetRoutingsAsync(currentUser.TenantId, page, pageSize, ct);
        return PagedOk(result);
    }
}

public record StartJobCardRequest(Guid WorkstationId, Guid? MachineId, List<Guid> EmployeeIds);
public record CompleteJobCardRequest(int OutputQuantity, int RejectQuantity, int ReworkQuantity, decimal LaborCost, decimal MachineCost);
