using DVN.EOS.IAM.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVN.EOS.Web.Infrastructure.Persistence.Configurations;

public class UserEntityConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", "iam");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Email).HasMaxLength(256).IsRequired();
        builder.Property(u => u.NormalizedEmail).HasMaxLength(256).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(512).IsRequired();
        builder.Property(u => u.FullName).HasMaxLength(200).IsRequired();
        builder.Property(u => u.Department).HasMaxLength(100);
        builder.Property(u => u.LastLoginIP).HasMaxLength(45);
        builder.Property(u => u.ActivationToken).HasMaxLength(512);
        builder.Property(u => u.MFATOTPSecret).HasMaxLength(256);

        builder.Property(u => u.FailedLoginAttempts).IsRequired().HasDefaultValue(0);
        builder.Property(u => u.IsActive).IsRequired().HasDefaultValue(true);
        builder.Property(u => u.MFAEnabled).IsRequired().HasDefaultValue(false);
        builder.Property(u => u.MustChangePassword).IsRequired().HasDefaultValue(false);
        builder.Property(u => u.IsDeleted).IsRequired().HasDefaultValue(false);

        builder.HasIndex(u => new { u.NormalizedEmail, u.TenantId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(u => new { u.TenantId, u.IsActive, u.IsDeleted });

        builder.HasMany(u => u.UserRoles)
            .WithOne()
            .HasForeignKey(ur => ur.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(u => u.DomainEvents);
    }
}

public class UserRoleEntityConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("UserRoles", "iam");
        builder.HasKey(ur => ur.Id);

        builder.HasIndex(ur => new { ur.UserId, ur.RoleId }).IsUnique();
        builder.HasIndex(ur => ur.RoleId);
    }
}

public class RoleEntityConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles", "iam");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.RoleCode).HasMaxLength(100).IsRequired();
        builder.Property(r => r.RoleName).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(500);
        builder.Property(r => r.IsActive).IsRequired().HasDefaultValue(true);
        builder.Property(r => r.IsMFARequired).IsRequired().HasDefaultValue(false);
        builder.Property(r => r.BypassDataScope).IsRequired().HasDefaultValue(false);
        builder.Property(r => r.IsSystemRole).IsRequired().HasDefaultValue(false);
        builder.Property(r => r.IsDeleted).IsRequired().HasDefaultValue(false);

        builder.HasIndex(r => new { r.TenantId, r.RoleCode }).IsUnique();

        builder.HasMany(r => r.Permissions)
            .WithOne()
            .HasForeignKey(rp => rp.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(r => r.DomainEvents);
    }
}

public class RolePermissionEntityConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("RolePermissions", "iam");
        builder.HasKey(rp => rp.Id);
        builder.HasIndex(rp => new { rp.RoleId, rp.PermissionId }).IsUnique();
        builder.HasIndex(rp => rp.PermissionId);
    }
}

public class PermissionEntityConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("Permissions", "iam");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.PermissionCode).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Module).HasMaxLength(100).IsRequired();
        builder.Property(p => p.Resource).HasMaxLength(100).IsRequired();
        builder.Property(p => p.Action).HasMaxLength(50).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(500);

        builder.HasIndex(p => p.PermissionCode).IsUnique();
    }
}

public class UserSessionEntityConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("UserSessions", "iam");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.RefreshTokenHash).HasMaxLength(512).IsRequired();
        builder.Property(s => s.DeviceInfo).HasMaxLength(500);
        builder.Property(s => s.IPAddress).HasMaxLength(45);
        builder.Property(s => s.UserAgent).HasMaxLength(500);
        builder.Property(s => s.IsRevoked).IsRequired().HasDefaultValue(false);

        builder.HasIndex(s => new { s.UserId, s.IsRevoked, s.ExpiresAt });
        builder.HasIndex(s => s.RefreshTokenHash);

        builder.Ignore(s => s.IsExpired);
        builder.Ignore(s => s.IsValid);
    }
}

public class MFABackupCodeEntityConfiguration : IEntityTypeConfiguration<MFABackupCode>
{
    public void Configure(EntityTypeBuilder<MFABackupCode> builder)
    {
        builder.ToTable("MFABackupCodes", "iam");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.CodeHash).HasMaxLength(512).IsRequired();
        builder.Property(m => m.IsUsed).IsRequired().HasDefaultValue(false);

        builder.HasIndex(m => new { m.UserId, m.IsUsed });
    }
}

public class AuthAuditEntryEntityConfiguration : IEntityTypeConfiguration<AuthAuditEntry>
{
    public void Configure(EntityTypeBuilder<AuthAuditEntry> builder)
    {
        builder.ToTable("AuthAuditLog", "iam");
        builder.HasKey(a => a.LogId);

        builder.Property(a => a.EventType).HasMaxLength(100).IsRequired();
        builder.Property(a => a.IPAddress).HasMaxLength(45);
        builder.Property(a => a.UserAgent).HasMaxLength(500);
        builder.Property(a => a.Email).HasMaxLength(256);
        builder.Property(a => a.FailureReason).HasMaxLength(500);
        builder.Property(a => a.IsSuccess).IsRequired();

        builder.HasIndex(a => new { a.UserId, a.OccurredAt });
        builder.HasIndex(a => a.OccurredAt);
    }
}
