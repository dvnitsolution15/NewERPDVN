using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.IAM.Domain;

public class UserSession : Entity<Guid>
{
    public Guid UserId { get; private set; }
    public TenantId TenantId { get; private set; } = default!;
    public string RefreshTokenHash { get; private set; } = default!;
    public string? DeviceInfo { get; private set; }
    public string? IPAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset LastActivityAt { get; private set; }
    public bool IsRevoked { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsExpired => DateTimeOffset.UtcNow > ExpiresAt;
    public bool IsValid => !IsRevoked && !IsExpired;

    private UserSession() { }

    public static UserSession Create(
        Guid userId,
        TenantId tenantId,
        string refreshTokenHash,
        string? deviceInfo,
        string? ipAddress,
        string? userAgent,
        int expiryDays = 30)
    {
        return new UserSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TenantId = tenantId,
            RefreshTokenHash = refreshTokenHash,
            DeviceInfo = deviceInfo,
            IPAddress = ipAddress,
            UserAgent = userAgent,
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(expiryDays),
            LastActivityAt = DateTimeOffset.UtcNow,
            IsRevoked = false
        };
    }

    public void Revoke()
    {
        IsRevoked = true;
        RevokedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateActivity() => LastActivityAt = DateTimeOffset.UtcNow;

    public void RotateToken(string newTokenHash)
    {
        RefreshTokenHash = newTokenHash;
        ExpiresAt = DateTimeOffset.UtcNow.AddDays(30);
        LastActivityAt = DateTimeOffset.UtcNow;
    }
}
