using DVN.EOS.MetalAccounting.Application;
using DVN.EOS.MetalAccounting.Application.Commands;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.Web.Middleware;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DVN.EOS.Web.Api.Controllers;

[Route("api/v1/metal")]
public class MetalController(IMediator mediator,
    IMetalLedgerRepository metalRepo,
    IMetalFixingRepository fixingRepo,
    DVN.EOS.SharedKernel.Application.ICurrentUserService currentUser) : BaseApiController
{
    [HttpGet("balances")]
    [RequirePermission(PermissionCodes.Metal.BalanceView)]
    public async Task<IActionResult> GetBalances(CancellationToken ct = default)
    {
        var result = await metalRepo.GetAllBalancesAsync(currentUser.TenantId, ct);
        return ApiOk(result);
    }

    [HttpGet("ledger")]
    [RequirePermission(PermissionCodes.Metal.LedgerView)]
    public async Task<IActionResult> GetLedger(
        [FromQuery] string? metalType = null,
        [FromQuery] decimal? karat = null,
        [FromQuery] string? movementType = null,
        [FromQuery] DateTimeOffset? fromDate = null,
        [FromQuery] DateTimeOffset? toDate = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var result = await metalRepo.GetEntriesAsync(
            currentUser.TenantId, metalType, karat, movementType, fromDate, toDate, page, pageSize, ct);
        return PagedOk(result);
    }

    [HttpGet("reports/audit")]
    [RequirePermission(PermissionCodes.Metal.ReportsView)]
    public async Task<IActionResult> GetAuditReport(
        [FromQuery] string metalType = "Gold",
        [FromQuery] decimal karat = 750,
        [FromQuery] DateTimeOffset? fromDate = null,
        [FromQuery] DateTimeOffset? toDate = null,
        CancellationToken ct = default)
    {
        var from = fromDate ?? DateTimeOffset.UtcNow.AddMonths(-1);
        var to = toDate ?? DateTimeOffset.UtcNow;
        var result = await metalRepo.GetAuditReportAsync(currentUser.TenantId, metalType, karat, from, to, ct);
        return ApiOk(result);
    }

    [HttpPost("receipts")]
    [RequirePermission(PermissionCodes.Metal.LedgerReceipt)]
    public async Task<IActionResult> PostReceipt([FromBody] PostMetalReceiptCommand cmd, CancellationToken ct = default)
    {
        var result = await mediator.Send(cmd, ct);
        return result.IsSuccess ? ApiOk(result.Value) : FromResult(result);
    }

    [HttpPost("adjustments")]
    [RequirePermission(PermissionCodes.Metal.LedgerAdjust)]
    public async Task<IActionResult> PostAdjustment([FromBody] PostMetalAdjustmentCommand cmd, CancellationToken ct = default)
    {
        var result = await mediator.Send(cmd, ct);
        return result.IsSuccess ? ApiOk(result.Value) : FromResult(result);
    }

    [HttpGet("fixings/unfixed")]
    [RequirePermission(PermissionCodes.Metal.FixingView)]
    public async Task<IActionResult> GetUnfixedOrders(CancellationToken ct = default)
    {
        var result = await fixingRepo.GetUnfixedAsync(currentUser.TenantId, ct);
        return ApiOk(result);
    }

    [HttpPost("fixings/{id:guid}/record")]
    [RequirePermission(PermissionCodes.Metal.FixingRecord)]
    public async Task<IActionResult> ConfirmFixing(Guid id, [FromBody] ConfirmMetalFixingCommand cmd, CancellationToken ct = default)
    {
        var result = await mediator.Send(cmd with { FixingId = id }, ct);
        return result.IsSuccess ? ApiOk(result.Value) : FromResult(result);
    }
}
