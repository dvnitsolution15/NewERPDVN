using DVN.EOS.IAM.Application.Commands;
using DVN.EOS.IAM.Application.Queries;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.Web.Middleware;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DVN.EOS.Web.Api.Controllers;

[Route("api/v1/iam")]
public class IAMController(IMediator mediator) : BaseApiController
{
    // ── Users ────────────────────────────────────────────────
    [HttpGet("users")]
    [RequirePermission(PermissionCodes.IAM.UsersView)]
    public async Task<IActionResult> GetUsers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] string? department = null,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetUsersQuery(page, pageSize, search, isActive, department), ct);
        return result.IsSuccess ? PagedOk(result.Value) : FromResult(result);
    }

    [HttpGet("users/{userId:guid}")]
    [RequirePermission(PermissionCodes.IAM.UsersView)]
    public async Task<IActionResult> GetUser(Guid userId, CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetUserByIdQuery(userId), ct);
        return result.IsSuccess ? ApiOk(result.Value) : FromResult(result);
    }

    [HttpPost("users")]
    [RequirePermission(PermissionCodes.IAM.UsersCreate)]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserCommand command, CancellationToken ct = default)
    {
        var result = await mediator.Send(command, ct);
        return result.IsSuccess ? ApiCreated(result.Value) : FromResult(result);
    }

    [HttpPut("users/{userId:guid}")]
    [RequirePermission(PermissionCodes.IAM.UsersEdit)]
    public async Task<IActionResult> UpdateUser(Guid userId, [FromBody] UpdateUserRequest body, CancellationToken ct = default)
    {
        var result = await mediator.Send(new UpdateUserCommand(userId, body.FullName, body.Department, body.EmployeeId), ct);
        return result.IsSuccess ? ApiOk(result.Value) : FromResult(result);
    }

    [HttpDelete("users/{userId:guid}")]
    [RequirePermission(PermissionCodes.IAM.UsersDeactivate)]
    public async Task<IActionResult> DeactivateUser(Guid userId, CancellationToken ct = default)
    {
        var result = await mediator.Send(new DeactivateUserCommand(userId), ct);
        return result.IsSuccess ? ApiNoContent() : FromResult(result);
    }

    [HttpPost("users/{userId:guid}/roles")]
    [RequirePermission(PermissionCodes.IAM.UsersEdit)]
    public async Task<IActionResult> AssignRole(Guid userId, [FromBody] RoleAssignmentRequest body, CancellationToken ct = default)
    {
        var result = await mediator.Send(new AssignRoleCommand(userId, body.RoleId), ct);
        return result.IsSuccess ? ApiNoContent() : FromResult(result);
    }

    [HttpDelete("users/{userId:guid}/roles/{roleId:guid}")]
    [RequirePermission(PermissionCodes.IAM.UsersEdit)]
    public async Task<IActionResult> RevokeRole(Guid userId, Guid roleId, CancellationToken ct = default)
    {
        var result = await mediator.Send(new RevokeRoleCommand(userId, roleId), ct);
        return result.IsSuccess ? ApiNoContent() : FromResult(result);
    }

    [HttpPost("users/{userId:guid}/reset-mfa")]
    [RequirePermission(PermissionCodes.IAM.UsersAdmin)]
    public async Task<IActionResult> ResetMFA(Guid userId, CancellationToken ct = default)
    {
        var result = await mediator.Send(new ResetMFACommand(userId), ct);
        return result.IsSuccess ? ApiNoContent() : FromResult(result);
    }

    // ── Roles ────────────────────────────────────────────────
    [HttpGet("roles")]
    [RequirePermission(PermissionCodes.IAM.RolesView)]
    public async Task<IActionResult> GetRoles(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 100,
        [FromQuery] string? search = null, CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetRolesQuery(page, pageSize, search), ct);
        return result.IsSuccess ? PagedOk(result.Value) : FromResult(result);
    }

    [HttpPost("roles")]
    [RequirePermission(PermissionCodes.IAM.RolesCreate)]
    public async Task<IActionResult> CreateRole([FromBody] CreateRoleCommand command, CancellationToken ct = default)
    {
        var result = await mediator.Send(command, ct);
        return result.IsSuccess ? ApiCreated(result.Value) : FromResult(result);
    }

    [HttpPut("roles/{roleId:guid}/permissions")]
    [RequirePermission(PermissionCodes.IAM.RolesEdit)]
    public async Task<IActionResult> UpdateRolePermissions(Guid roleId, [FromBody] UpdatePermissionsRequest body, CancellationToken ct = default)
    {
        var result = await mediator.Send(new UpdateRolePermissionsCommand(roleId, body.PermissionIds), ct);
        return result.IsSuccess ? ApiNoContent() : FromResult(result);
    }

    // ── Permissions ─────────────────────────────────────────
    [HttpGet("permissions")]
    [RequirePermission(PermissionCodes.IAM.PermissionsView)]
    public async Task<IActionResult> GetPermissions(CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetPermissionsQuery(), ct);
        return result.IsSuccess ? ApiOk(result.Value) : FromResult(result);
    }
}

public record UpdateUserRequest(string FullName, string? Department, Guid? EmployeeId);
public record RoleAssignmentRequest(Guid RoleId);
public record UpdatePermissionsRequest(List<Guid> PermissionIds);
