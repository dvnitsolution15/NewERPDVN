using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.IAM.Domain;

public class Role : AggregateRoot<Guid>
{
    private readonly List<RolePermission> _permissions = new();

    public string RoleCode { get; private set; } = default!;
    public string RoleName { get; private set; } = default!;
    public string? Description { get; private set; }
    public bool IsMFARequired { get; private set; }
    public bool BypassDataScope { get; private set; }
    public bool IsSystemRole { get; private set; }
    public bool IsActive { get; private set; }

    public IReadOnlyList<RolePermission> Permissions => _permissions.AsReadOnly();

    private Role() { }

    public static Role Create(
        TenantId tenantId,
        string roleCode,
        string roleName,
        string? description,
        bool isMFARequired,
        bool bypassDataScope,
        bool isSystemRole,
        UserId createdBy)
    {
        var role = new Role
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            RoleCode = roleCode.ToUpperInvariant(),
            RoleName = roleName,
            Description = description,
            IsMFARequired = isMFARequired,
            BypassDataScope = bypassDataScope,
            IsSystemRole = isSystemRole,
            IsActive = true
        };
        role.SetCreated(createdBy);
        return role;
    }

    public void GrantPermission(Guid permissionId, UserId grantedBy)
    {
        if (_permissions.Any(p => p.PermissionId == permissionId)) return;
        _permissions.Add(new RolePermission(Id, permissionId, grantedBy));
        SetUpdated(grantedBy);
    }

    public void RevokePermission(Guid permissionId, UserId revokedBy)
    {
        var perm = _permissions.FirstOrDefault(p => p.PermissionId == permissionId);
        if (perm is not null)
        {
            _permissions.Remove(perm);
            SetUpdated(revokedBy);
        }
    }

    public void ReplacePermissions(IEnumerable<Guid> permissionIds, UserId updatedBy)
    {
        _permissions.Clear();
        foreach (var id in permissionIds)
            _permissions.Add(new RolePermission(Id, id, updatedBy));
        SetUpdated(updatedBy);
    }

    public void Update(string roleName, string? description, bool isMFARequired, UserId updatedBy)
    {
        RoleName = roleName;
        Description = description;
        IsMFARequired = isMFARequired;
        SetUpdated(updatedBy);
    }

    public void Deactivate(UserId updatedBy)
    {
        IsActive = false;
        SetUpdated(updatedBy);
    }
}

public class RolePermission : Entity<Guid>
{
    public Guid RoleId { get; private set; }
    public Guid PermissionId { get; private set; }
    public DateTimeOffset GrantedAt { get; private set; }
    public UserId GrantedBy { get; private set; } = default!;

    private RolePermission() { }

    internal RolePermission(Guid roleId, Guid permissionId, UserId grantedBy)
    {
        Id = Guid.NewGuid();
        RoleId = roleId;
        PermissionId = permissionId;
        GrantedAt = DateTimeOffset.UtcNow;
        GrantedBy = grantedBy;
    }
}
