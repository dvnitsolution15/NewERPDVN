using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using System.Security.Claims;
using System.Text.Json;

namespace DVN.EOS.Web.Infrastructure.Services;

public class CurrentUserService(
    IHttpContextAccessor httpContextAccessor,
    EosDbContext db,
    IDistributedCache cache) : ICurrentUserService
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public UserId UserId
    {
        get
        {
            var id = Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? Principal?.FindFirstValue("sub");
            return id is not null && Guid.TryParse(id, out var guid)
                ? new UserId(guid)
                : UserId.System;
        }
    }

    public TenantId TenantId
    {
        get
        {
            var id = Principal?.FindFirstValue("tenant_id");
            return id is not null && Guid.TryParse(id, out var guid)
                ? new TenantId(guid)
                : TenantId.Empty;
        }
    }

    public string Email => Principal?.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
    public string FullName => Principal?.FindFirstValue(ClaimTypes.Name) ?? string.Empty;

    // System/admin account bypasses all permission checks
    public bool IsSystemAccount => Principal?.FindFirstValue("bypass_data_scope") == "true"
        || Principal?.FindFirstValue("is_system") == "true";

    public IReadOnlyList<string> Roles =>
        (IReadOnlyList<string>?)Principal?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList()
        ?? Array.Empty<string>();

    // Permissions: JWT fast path (Bearer token) OR DB/cache path (cookie auth)
    public IReadOnlyList<string> Permissions
    {
        get
        {
            var claimPerms = Principal?.FindAll("permission").Select(c => c.Value).ToList();
            if (claimPerms is { Count: > 0 }) return claimPerms;
            return GetPermissionsFromCacheOrDb();
        }
    }

    public bool HasPermission(string permissionCode)
    {
        if (IsSystemAccount) return true;

        // JWT fast path
        var claimPerms = Principal?.FindAll("permission").Select(c => c.Value).ToList();
        if (claimPerms is { Count: > 0 })
            return claimPerms.Contains(permissionCode, StringComparer.OrdinalIgnoreCase);

        // Cookie auth: load from cache or DB
        var perms = GetPermissionsFromCacheOrDb();
        return perms.Contains(permissionCode, StringComparer.OrdinalIgnoreCase);
    }

    private IReadOnlyList<string> GetPermissionsFromCacheOrDb()
    {
        if (!Guid.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Array.Empty<string>();

        var cacheKey = $"user-perms:{userId}";

        // Check cache
        var cached = cache.GetString(cacheKey);
        if (cached is not null)
        {
            var list = JsonSerializer.Deserialize<List<string>>(cached);
            return (IReadOnlyList<string>?)list ?? Array.Empty<string>();
        }

        // Load from DB synchronously (acceptable for first request per user per 15 min)
        var roleIds = db.UserRoles
            .Where(ur => ur.UserId == userId)
            .Select(ur => ur.RoleId)
            .ToList();

        var permIds = db.RolePermissions
            .Where(rp => roleIds.Contains(rp.RoleId))
            .Select(rp => rp.PermissionId)
            .Distinct()
            .ToList();

        var permissions = db.Permissions
            .Where(p => permIds.Contains(p.Id))
            .Select(p => p.PermissionCode)
            .ToList();

        // Cache for 15 minutes (invalidated on role change via IDistributedCache.Remove)
        cache.SetString(cacheKey, JsonSerializer.Serialize(permissions),
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15)
            });

        return permissions;
    }
}