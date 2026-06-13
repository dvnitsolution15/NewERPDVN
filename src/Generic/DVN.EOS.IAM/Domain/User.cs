using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.IAM.Domain;

public class User : AggregateRoot<Guid>
{
    private readonly List<UserRole> _userRoles = new();

    public string Email { get; private set; } = default!;
    public string NormalizedEmail { get; private set; } = default!;
    public string PasswordHash { get; private set; } = default!;
    public string FullName { get; private set; } = default!;
    public string? Department { get; private set; }
    public Guid? EmployeeId { get; private set; }
    public bool IsActive { get; private set; }
    public bool MFAEnabled { get; private set; }
    public string? MFATOTPSecret { get; private set; }
    public int FailedLoginAttempts { get; private set; }
    public DateTimeOffset? LockoutUntil { get; private set; }
    public DateTimeOffset? LastLoginAt { get; private set; }
    public string? LastLoginIP { get; private set; }
    public DateTimeOffset? PasswordChangedAt { get; private set; }
    public bool MustChangePassword { get; private set; }
    public string? ActivationToken { get; private set; }
    public DateTimeOffset? ActivationExpiry { get; private set; }

    public IReadOnlyList<UserRole> UserRoles => _userRoles.AsReadOnly();

    private User() { }

    public static User Create(
        TenantId tenantId,
        string email,
        string passwordHash,
        string fullName,
        string? department,
        UserId createdBy)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Email = email.Trim().ToLowerInvariant(),
            NormalizedEmail = email.Trim().ToUpperInvariant(),
            PasswordHash = passwordHash,
            FullName = fullName.Trim(),
            Department = department,
            IsActive = false,
            MFAEnabled = false,
            FailedLoginAttempts = 0,
            MustChangePassword = false,
            ActivationToken = Guid.NewGuid().ToString("N"),
            ActivationExpiry = DateTimeOffset.UtcNow.AddHours(48)
        };
        user.SetCreated(createdBy);
        return user;
    }

    public void Activate(UserId activatedBy)
    {
        IsActive = true;
        ActivationToken = null;
        ActivationExpiry = null;
        PasswordChangedAt = DateTimeOffset.UtcNow;
        SetUpdated(activatedBy);
        RaiseDomainEvent(new UserActivatedEvent(TenantId, new UserId(Id)));
    }

    public bool IsLockedOut => LockoutUntil.HasValue && LockoutUntil > DateTimeOffset.UtcNow;

    public void RecordFailedLogin()
    {
        FailedLoginAttempts++;
        if (FailedLoginAttempts >= 5)
            LockoutUntil = DateTimeOffset.UtcNow.AddMinutes(30);
    }

    public void RecordSuccessfulLogin(string ipAddress)
    {
        FailedLoginAttempts = 0;
        LockoutUntil = null;
        LastLoginAt = DateTimeOffset.UtcNow;
        LastLoginIP = ipAddress;
    }

    public void ChangePassword(string newPasswordHash, UserId changedBy)
    {
        PasswordHash = newPasswordHash;
        PasswordChangedAt = DateTimeOffset.UtcNow;
        MustChangePassword = false;
        SetUpdated(changedBy);
    }

    public void EnrollMFA(string totpSecret, UserId updatedBy)
    {
        MFATOTPSecret = totpSecret;
        MFAEnabled = true;
        SetUpdated(updatedBy);
    }

    public void ResetMFA(UserId resetBy)
    {
        MFATOTPSecret = null;
        MFAEnabled = false;
        SetUpdated(resetBy);
    }

    public void Deactivate(UserId deactivatedBy)
    {
        IsActive = false;
        SetUpdated(deactivatedBy);
    }

    public void Reactivate(string newActivationToken, UserId reactivatedBy)
    {
        IsActive = false;
        ActivationToken = newActivationToken;
        ActivationExpiry = DateTimeOffset.UtcNow.AddHours(48);
        SetUpdated(reactivatedBy);
    }

    public void UnlockAccount(UserId unlockedBy)
    {
        FailedLoginAttempts = 0;
        LockoutUntil = null;
        SetUpdated(unlockedBy);
    }

    public void Update(string fullName, string? department, Guid? employeeId, UserId updatedBy)
    {
        FullName = fullName;
        Department = department;
        EmployeeId = employeeId;
        SetUpdated(updatedBy);
    }

    public void AssignRole(Guid roleId, UserId assignedBy)
    {
        if (_userRoles.Any(r => r.RoleId == roleId)) return;
        _userRoles.Add(new UserRole(Id, roleId, assignedBy));
        SetUpdated(assignedBy);
    }

    public void RevokeRole(Guid roleId, UserId revokedBy)
    {
        var ur = _userRoles.FirstOrDefault(r => r.RoleId == roleId);
        if (ur is not null)
        {
            _userRoles.Remove(ur);
            SetUpdated(revokedBy);
        }
    }
}

public class UserRole : Entity<Guid>
{
    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }
    public DateTimeOffset AssignedAt { get; private set; }
    public DVN.EOS.SharedKernel.Primitives.UserId AssignedBy { get; private set; } = default!;
    public DateTimeOffset? ExpiresAt { get; private set; }

    private UserRole() { }

    internal UserRole(Guid userId, Guid roleId, DVN.EOS.SharedKernel.Primitives.UserId assignedBy, DateTimeOffset? expiresAt = null)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        RoleId = roleId;
        AssignedAt = DateTimeOffset.UtcNow;
        AssignedBy = assignedBy;
        ExpiresAt = expiresAt;
    }
}
