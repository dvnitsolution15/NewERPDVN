using DVN.EOS.IAM.Application.DTOs;
using DVN.EOS.IAM.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using FluentValidation;

namespace DVN.EOS.IAM.Application.Commands;

public record UpdateUserCommand(Guid UserId, string FullName, string? Department, Guid? EmployeeId) : ICommand<UserDto>;

public class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Department).MaximumLength(100);
    }
}

public class UpdateUserCommandHandler(
    IUserRepository userRepo,
    ICurrentUserService currentUser) : ICommandHandler<UpdateUserCommand, UserDto>
{
    public async Task<Result<UserDto>> Handle(UpdateUserCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.IAM.UsersEdit))
            return Result<UserDto>.Forbidden();

        var user = await userRepo.GetByIdAsync(cmd.UserId, currentUser.TenantId, ct);
        if (user is null) return Result<UserDto>.NotFound("User", cmd.UserId);

        user.Update(cmd.FullName, cmd.Department, cmd.EmployeeId, currentUser.UserId);
        await userRepo.SaveAsync(user, ct);

        return Result<UserDto>.Success(new UserDto(
            user.Id, user.Email, user.FullName, user.Department, user.IsActive,
            user.MFAEnabled, user.LastLoginAt, user.LastLoginIP, user.IsDeleted, user.CreatedAt, []));
    }
}

public record DeactivateUserCommand(Guid UserId) : ICommand;

public class DeactivateUserCommandHandler(
    IUserRepository userRepo,
    ICurrentUserService currentUser) : ICommandHandler<DeactivateUserCommand>
{
    public async Task<Result> Handle(DeactivateUserCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.IAM.UsersDeactivate))
            return Result.Forbidden();

        var user = await userRepo.GetByIdAsync(cmd.UserId, currentUser.TenantId, ct);
        if (user is null) return Result.NotFound("User", cmd.UserId);

        user.Deactivate(currentUser.UserId);
        await userRepo.SaveAsync(user, ct);
        return Result.Success();
    }
}

public record AssignRoleCommand(Guid UserId, Guid RoleId) : ICommand;

public class AssignRoleCommandHandler(
    IUserRepository userRepo,
    ICurrentUserService currentUser) : ICommandHandler<AssignRoleCommand>
{
    public async Task<Result> Handle(AssignRoleCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.IAM.UsersEdit))
            return Result.Forbidden();

        var user = await userRepo.GetByIdAsync(cmd.UserId, currentUser.TenantId, ct);
        if (user is null) return Result.NotFound("User", cmd.UserId);

        user.AssignRole(cmd.RoleId, currentUser.UserId);
        await userRepo.SaveAsync(user, ct);
        return Result.Success();
    }
}

public record RevokeRoleCommand(Guid UserId, Guid RoleId) : ICommand;

public class RevokeRoleCommandHandler(
    IUserRepository userRepo,
    ICurrentUserService currentUser) : ICommandHandler<RevokeRoleCommand>
{
    public async Task<Result> Handle(RevokeRoleCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.IAM.UsersEdit))
            return Result.Forbidden();

        var user = await userRepo.GetByIdAsync(cmd.UserId, currentUser.TenantId, ct);
        if (user is null) return Result.NotFound("User", cmd.UserId);

        user.RevokeRole(cmd.RoleId, currentUser.UserId);
        await userRepo.SaveAsync(user, ct);
        return Result.Success();
    }
}

public record ResetMFACommand(Guid UserId) : ICommand;

public class ResetMFACommandHandler(
    IUserRepository userRepo,
    ICurrentUserService currentUser) : ICommandHandler<ResetMFACommand>
{
    public async Task<Result> Handle(ResetMFACommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.IAM.UsersAdmin))
            return Result.Forbidden();

        var user = await userRepo.GetByIdAsync(cmd.UserId, currentUser.TenantId, ct);
        if (user is null) return Result.NotFound("User", cmd.UserId);

        user.ResetMFA(currentUser.UserId);
        await userRepo.SaveAsync(user, ct);
        return Result.Success();
    }
}
