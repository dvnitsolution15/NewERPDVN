using DVN.EOS.IAM.Application.DTOs;
using DVN.EOS.IAM.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.SharedKernel.Primitives;
using FluentValidation;

namespace DVN.EOS.IAM.Application.Commands;

public record CreateUserCommand(
    string Email,
    string FullName,
    string? Department,
    Guid? EmployeeId,
    List<Guid> RoleIds,
    string? TemporaryPassword = null) : ICommand<UserDto>;

public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Department).MaximumLength(100);
        RuleFor(x => x.RoleIds).NotNull();
    }
}

public class CreateUserCommandHandler(
    IUserRepository userRepo,
    IRoleRepository roleRepo,
    ICurrentUserService currentUser,
    INotificationService notifications,
    ISequenceGenerator sequences) : ICommandHandler<CreateUserCommand, UserDto>
{
    public async Task<Result<UserDto>> Handle(CreateUserCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.IAM.UsersCreate))
            return Result<UserDto>.Forbidden();

        var tenantId = currentUser.TenantId;
        var existing = await userRepo.GetByEmailAsync(cmd.Email, tenantId, ct);
        if (existing is not null)
            return Result<UserDto>.Conflict($"A user with email '{cmd.Email}' already exists.");

        // Hash the password (temporary or auto-generated)
        var rawPassword = cmd.TemporaryPassword ?? GenerateTemporaryPassword();
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(rawPassword, workFactor: 12);

        var user = User.Create(
            tenantId: tenantId,
            email: cmd.Email,
            passwordHash: passwordHash,
            fullName: cmd.FullName,
            department: cmd.Department,
            createdBy: currentUser.UserId);

        if (cmd.EmployeeId.HasValue)
            user.Update(cmd.FullName, cmd.Department, cmd.EmployeeId, currentUser.UserId);

        // Assign roles
        foreach (var roleId in cmd.RoleIds)
            user.AssignRole(roleId, currentUser.UserId);

        await userRepo.SaveAsync(user, ct);

        // Send activation email
        await notifications.SendAsync(new NotificationRequest(
            TenantId: tenantId,
            EventCode: "USER_ACTIVATION",
            RecipientUserId: new UserId(user.Id),
            RecipientEmail: user.Email,
            Variables: new()
            {
                ["FullName"] = user.FullName,
                ["ActivationToken"] = user.ActivationToken ?? "",
                ["ExpiryHours"] = "48"
            },
            Channels: ["Email"]), ct);

        var roles = await roleRepo.GetByIdsAsync(cmd.RoleIds, tenantId, ct);
        return Result<UserDto>.Success(MapToDto(user, roles));
    }

    private static string GenerateTemporaryPassword()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789!@#$";
        return new string(Enumerable.Range(0, 12)
            .Select(_ => chars[Random.Shared.Next(chars.Length)]).ToArray());
    }

    private static UserDto MapToDto(User user, List<Role> roles) => new(
        UserId: user.Id,
        Email: user.Email,
        FullName: user.FullName,
        Department: user.Department,
        IsActive: user.IsActive,
        MFAEnabled: user.MFAEnabled,
        LastLoginAt: user.LastLoginAt,
        LastLoginIP: user.LastLoginIP,
        IsDeleted: user.IsDeleted,
        CreatedAt: user.CreatedAt,
        Roles: roles.Select(r => new RoleSummaryDto(r.Id, r.RoleCode, r.RoleName)).ToList());
}
