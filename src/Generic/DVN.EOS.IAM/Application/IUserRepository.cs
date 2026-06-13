using DVN.EOS.IAM.Application.DTOs;
using DVN.EOS.IAM.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.IAM.Application;

public interface IUserRepository : IRepository<User, Guid>
{
    Task<User?> GetByEmailAsync(string email, TenantId tenantId, CancellationToken ct = default);
    Task<PagedResult<UserListItemDto>> GetUsersAsync(
        TenantId tenantId, int page, int pageSize,
        string? search, bool? isActive, string? department, CancellationToken ct = default);
}

public interface IRoleRepository : IRepository<Role, Guid>
{
    Task<List<Role>> GetByIdsAsync(List<Guid> ids, TenantId tenantId, CancellationToken ct = default);
    Task<PagedResult<RoleDto>> GetRolesAsync(
        TenantId tenantId, int page, int pageSize, string? search, CancellationToken ct = default);
    Task<Role?> GetByCodeAsync(string roleCode, TenantId tenantId, CancellationToken ct = default);
}

public interface IPermissionRepository
{
    Task<List<Permission>> GetAllAsync(CancellationToken ct = default);
    Task<List<Permission>> GetByCodesAsync(IEnumerable<string> codes, CancellationToken ct = default);
}
