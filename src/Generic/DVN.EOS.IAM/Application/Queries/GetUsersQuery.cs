using DVN.EOS.IAM.Application.DTOs;
using DVN.EOS.IAM.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;

namespace DVN.EOS.IAM.Application.Queries;

public record GetUsersQuery(
    int Page = 1,
    int PageSize = 25,
    string? Search = null,
    bool? IsActive = null,
    string? Department = null) : IQuery<PagedResult<UserListItemDto>>;

public class GetUsersQueryHandler(
    IUserRepository userRepo,
    ICurrentUserService currentUser) : IQueryHandler<GetUsersQuery, PagedResult<UserListItemDto>>
{
    public async Task<Result<PagedResult<UserListItemDto>>> Handle(GetUsersQuery query, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.IAM.UsersView))
            return Result<PagedResult<UserListItemDto>>.Forbidden();

        var result = await userRepo.GetUsersAsync(
            currentUser.TenantId, query.Page, query.PageSize,
            query.Search, query.IsActive, query.Department, ct);

        return Result<PagedResult<UserListItemDto>>.Success(result);
    }
}

public record GetUserByIdQuery(Guid UserId) : IQuery<UserDto>;

public class GetUserByIdQueryHandler(
    IUserRepository userRepo,
    IRoleRepository roleRepo,
    ICurrentUserService currentUser) : IQueryHandler<GetUserByIdQuery, UserDto>
{
    public async Task<Result<UserDto>> Handle(GetUserByIdQuery query, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.IAM.UsersView))
            return Result<UserDto>.Forbidden();

        var user = await userRepo.GetByIdAsync(query.UserId, currentUser.TenantId, ct);
        if (user is null) return Result<UserDto>.NotFound("User", query.UserId);

        var roleIds = user.UserRoles.Select(r => r.RoleId).ToList();
        var roles = await roleRepo.GetByIdsAsync(roleIds, currentUser.TenantId, ct);

        return Result<UserDto>.Success(new UserDto(
            user.Id, user.Email, user.FullName, user.Department, user.IsActive,
            user.MFAEnabled, user.LastLoginAt, user.LastLoginIP, user.IsDeleted, user.CreatedAt,
            roles.Select(r => new RoleSummaryDto(r.Id, r.RoleCode, r.RoleName)).ToList()));
    }
}

public record GetRolesQuery(int Page = 1, int PageSize = 100, string? Search = null)
    : IQuery<PagedResult<RoleDto>>;

public class GetRolesQueryHandler(
    IRoleRepository roleRepo,
    ICurrentUserService currentUser) : IQueryHandler<GetRolesQuery, PagedResult<RoleDto>>
{
    public async Task<Result<PagedResult<RoleDto>>> Handle(GetRolesQuery query, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.IAM.RolesView))
            return Result<PagedResult<RoleDto>>.Forbidden();

        var result = await roleRepo.GetRolesAsync(
            currentUser.TenantId, query.Page, query.PageSize, query.Search, ct);
        return Result<PagedResult<RoleDto>>.Success(result);
    }
}

public record GetPermissionsQuery : IQuery<List<PermissionDto>>;

public class GetPermissionsQueryHandler(
    IPermissionRepository permRepo,
    ICurrentUserService currentUser) : IQueryHandler<GetPermissionsQuery, List<PermissionDto>>
{
    public async Task<Result<List<PermissionDto>>> Handle(GetPermissionsQuery query, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.IAM.PermissionsView))
            return Result<List<PermissionDto>>.Forbidden();

        var perms = await permRepo.GetAllAsync(ct);
        return Result<List<PermissionDto>>.Success(
            perms.Select(p => new PermissionDto(
                p.Id, p.PermissionCode, p.Module, p.Resource, p.Action, p.Description))
            .ToList());
    }
}
