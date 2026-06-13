using DVN.EOS.IAM.Application;
using DVN.EOS.IAM.Application.DTOs;
using DVN.EOS.IAM.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Repositories;

public class RoleRepository(EosDbContext db) : IRoleRepository
{
    public async Task<Role?> GetByIdAsync(Guid id, TenantId tenantId, CancellationToken ct = default) =>
        await db.Roles
            .Include(r => r.Permissions)
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId && !r.IsDeleted, ct);

    public async Task<Role?> GetByCodeAsync(string roleCode, TenantId tenantId, CancellationToken ct = default) =>
        await db.Roles
            .Include(r => r.Permissions)
            .FirstOrDefaultAsync(r => r.RoleCode == roleCode && r.TenantId == tenantId && !r.IsDeleted, ct);

    public async Task<List<Role>> GetByIdsAsync(List<Guid> ids, TenantId tenantId, CancellationToken ct = default) =>
        await db.Roles
            .Where(r => ids.Contains(r.Id) && r.TenantId == tenantId && r.IsActive && !r.IsDeleted)
            .ToListAsync(ct);

    public async Task<PagedResult<RoleDto>> GetRolesAsync(
        TenantId tenantId, int page, int pageSize, string? search, CancellationToken ct = default)
    {
        var query = db.Roles
            .Include(r => r.Permissions)
            .Where(r => r.TenantId == tenantId && !r.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(r => r.RoleName.Contains(search) || r.RoleCode.Contains(search));

        var total = await query.CountAsync(ct);
        var roles = await query.OrderBy(r => r.RoleName)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        var permIds = roles.SelectMany(r => r.Permissions.Select(p => p.PermissionId)).Distinct().ToList();
        var perms = await db.Permissions
            .Where(p => permIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var userCounts = await db.UserRoles
            .Where(ur => roles.Select(r => r.Id).Contains(ur.RoleId))
            .GroupBy(ur => ur.RoleId)
            .Select(g => new { RoleId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.RoleId, x => x.Count, ct);

        var items = roles.Select(r => new RoleDto(
            r.Id, r.RoleCode, r.RoleName, r.Description,
            r.IsMFARequired, r.BypassDataScope, r.IsSystemRole, r.IsActive,
            r.Permissions.Select(rp => perms.TryGetValue(rp.PermissionId, out var p)
                ? new PermissionDto(p.Id, p.PermissionCode, p.Module, p.Resource, p.Action, p.Description)
                : null!).Where(x => x is not null).ToList(),
            userCounts.GetValueOrDefault(r.Id, 0))).ToList();

        return new PagedResult<RoleDto>(items, page, pageSize, total);
    }

    public async Task SaveAsync(Role aggregate, CancellationToken ct = default)
    {
        var entry = db.Entry(aggregate);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            db.Roles.Add(aggregate);
        await db.SaveChangesAsync(ct);
        aggregate.ClearDomainEvents();
    }
}

public class PermissionRepository(EosDbContext db) : IPermissionRepository
{
    public async Task<List<Permission>> GetAllAsync(CancellationToken ct = default) =>
        await db.Permissions.OrderBy(p => p.Module).ThenBy(p => p.Resource).ThenBy(p => p.Action).ToListAsync(ct);

    public async Task<List<Permission>> GetByCodesAsync(IEnumerable<string> codes, CancellationToken ct = default) =>
        await db.Permissions.Where(p => codes.Contains(p.PermissionCode)).ToListAsync(ct);
}
