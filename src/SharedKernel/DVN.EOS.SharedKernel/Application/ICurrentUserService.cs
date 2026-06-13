using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.SharedKernel.Application;

public interface ICurrentUserService
{
    UserId UserId { get; }
    TenantId TenantId { get; }
    string Email { get; }
    string FullName { get; }
    IReadOnlyList<string> Roles { get; }
    IReadOnlyList<string> Permissions { get; }
    bool HasPermission(string permissionCode);
    bool IsSystemAccount { get; }
}
