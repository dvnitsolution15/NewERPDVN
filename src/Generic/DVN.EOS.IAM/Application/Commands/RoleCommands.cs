using DVN.EOS.IAM.Application.DTOs;
using DVN.EOS.IAM.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using FluentValidation;

namespace DVN.EOS.IAM.Application.Commands;

public record CreateRoleCommand(
    string RoleCode,
    string RoleName,
    string? Description,
    bool IsMFARequired,
    List<Guid> PermissionIds) : ICommand<RoleDto>;

public class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleCommandValidator()
    {
        RuleFor(x => x.RoleCode).NotEmpty().MaximumLength(100)
            .Matches("^[A-Z_]+$").WithMessage("Role code must be uppercase letters and underscores only.");
        RuleFor(x => x.RoleName).NotEmpty().MaximumLength(200);
    }
}

public class CreateRoleCommandHandler(
    IRoleRepository roleRepo,
    ICurrentUserService currentUser) : ICommandHandler<CreateRoleCommand, RoleDto>
{
    public async Task<Result<RoleDto>> Handle(CreateRoleCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.IAM.RolesCreate))
            return Result<RoleDto>.Forbidden();

        var tenantId = currentUser.TenantId;

        var role = Role.Create(
            tenantId, cmd.RoleCode, cmd.RoleName, cmd.Description,
            cmd.IsMFARequired, bypassDataScope: false, isSystemRole: false, currentUser.UserId);

        foreach (var permId in cmd.PermissionIds)
            role.GrantPermission(permId, currentUser.UserId);

        await roleRepo.SaveAsync(role, ct);

        return Result<RoleDto>.Success(new RoleDto(
            role.Id, role.RoleCode, role.RoleName, role.Description,
            role.IsMFARequired, role.BypassDataScope, role.IsSystemRole, role.IsActive,
            Permissions: [], UserCount: 0));
    }
}

public record UpdateRolePermissionsCommand(Guid RoleId, List<Guid> PermissionIds) : ICommand;

public class UpdateRolePermissionsCommandHandler(
    IRoleRepository roleRepo,
    ICurrentUserService currentUser) : ICommandHandler<UpdateRolePermissionsCommand>
{
    public async Task<Result> Handle(UpdateRolePermissionsCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.IAM.RolesEdit))
            return Result.Forbidden();

        var role = await roleRepo.GetByIdAsync(cmd.RoleId, currentUser.TenantId, ct);
        if (role is null) return Result.NotFound("Role", cmd.RoleId);
        if (role.IsSystemRole) return Result.Forbidden("System roles cannot be modified.");

        role.ReplacePermissions(cmd.PermissionIds, currentUser.UserId);
        await roleRepo.SaveAsync(role, ct);
        return Result.Success();
    }
}
