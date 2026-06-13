namespace DVN.EOS.IAM.Application.DTOs;

public record UserDto(
    Guid UserId,
    string Email,
    string FullName,
    string? Department,
    bool IsActive,
    bool MFAEnabled,
    DateTimeOffset? LastLoginAt,
    string? LastLoginIP,
    bool IsDeleted,
    DateTimeOffset CreatedAt,
    List<RoleSummaryDto> Roles);

public record RoleSummaryDto(Guid RoleId, string RoleCode, string RoleName);

public record UserListItemDto(
    Guid UserId,
    string Email,
    string FullName,
    string? Department,
    bool IsActive,
    bool MFAEnabled,
    DateTimeOffset? LastLoginAt,
    int RoleCount);

public record RoleDto(
    Guid RoleId,
    string RoleCode,
    string RoleName,
    string? Description,
    bool IsMFARequired,
    bool BypassDataScope,
    bool IsSystemRole,
    bool IsActive,
    List<PermissionDto> Permissions,
    int UserCount);

public record PermissionDto(
    Guid PermissionId,
    string PermissionCode,
    string Module,
    string Resource,
    string Action,
    string? Description);

public record SessionDto(
    Guid SessionId,
    string? DeviceInfo,
    string? IPAddress,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset LastActivityAt,
    bool IsRevoked);
