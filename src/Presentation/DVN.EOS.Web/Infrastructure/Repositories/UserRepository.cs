using DVN.EOS.IAM.Application;
using DVN.EOS.IAM.Application.DTOs;
using DVN.EOS.IAM.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Repositories;

public class UserRepository(EosDbContext db) : IUserRepository
{
    public async Task<User?> GetByIdAsync(Guid id, TenantId tenantId, CancellationToken ct = default) =>
        await db.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Id == id && u.TenantId == tenantId && !u.IsDeleted, ct);

    public async Task<User?> GetByEmailAsync(string email, TenantId tenantId, CancellationToken ct = default) =>
        await db.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.NormalizedEmail == email.ToUpperInvariant()
                                   && u.TenantId == tenantId && !u.IsDeleted, ct);

    public async Task<PagedResult<UserListItemDto>> GetUsersAsync(
        TenantId tenantId, int page, int pageSize,
        string? search, bool? isActive, string? department, CancellationToken ct = default)
    {
        var query = db.Users
            .Where(u => u.TenantId == tenantId && !u.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(u => u.FullName.Contains(search) || u.Email.Contains(search));
        if (isActive.HasValue)
            query = query.Where(u => u.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(department))
            query = query.Where(u => u.Department == department);

        var total = await query.CountAsync(ct);
        var skip = (page - 1) * pageSize;

        var items = await query
            .OrderBy(u => u.FullName)
            .Skip(skip).Take(pageSize)
            .Select(u => new UserListItemDto(
                u.Id, u.Email, u.FullName, u.Department,
                u.IsActive, u.MFAEnabled, u.LastLoginAt,
                db.UserRoles.Count(ur => ur.UserId == u.Id)))
            .ToListAsync(ct);

        return new PagedResult<UserListItemDto>(items, page, pageSize, total);
    }

    public async Task SaveAsync(User aggregate, CancellationToken ct = default)
    {
        var entry = db.Entry(aggregate);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            db.Users.Add(aggregate);
        await db.SaveChangesAsync(ct);
        aggregate.ClearDomainEvents();
    }
}
