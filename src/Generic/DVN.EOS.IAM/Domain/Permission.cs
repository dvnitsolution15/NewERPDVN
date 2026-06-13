using DVN.EOS.SharedKernel.Domain;

namespace DVN.EOS.IAM.Domain;

public class Permission : Entity<Guid>
{
    public string PermissionCode { get; private set; } = default!;
    public string Module { get; private set; } = default!;
    public string Resource { get; private set; } = default!;
    public string Action { get; private set; } = default!;
    public string? Description { get; private set; }
    public bool IsSystemPermission { get; private set; }

    private Permission() { }

    public static Permission Create(string code, string description = "")
    {
        var parts = code.Split('.');
        if (parts.Length < 3)
            throw new ArgumentException($"Permission code '{code}' must follow format module.resource.action");

        return new Permission
        {
            Id = Guid.NewGuid(),
            PermissionCode = code,
            Module = parts[0],
            Resource = parts[1],
            Action = parts[2],
            Description = description,
            IsSystemPermission = true
        };
    }
}
