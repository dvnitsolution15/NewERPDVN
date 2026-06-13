using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.IAM.Domain;

public record UserActivatedEvent(TenantId TenantId, UserId UserId) : DomainEvent(TenantId);
public record UserDeactivatedEvent(TenantId TenantId, UserId UserId) : DomainEvent(TenantId);
public record UserLockedOutEvent(TenantId TenantId, UserId UserId, DateTimeOffset LockedUntil) : DomainEvent(TenantId);
public record MFAEnrolledEvent(TenantId TenantId, UserId UserId) : DomainEvent(TenantId);
public record MFAResetEvent(TenantId TenantId, UserId UserId, UserId ResetBy) : DomainEvent(TenantId);
public record PasswordChangedEvent(TenantId TenantId, UserId UserId) : DomainEvent(TenantId);
