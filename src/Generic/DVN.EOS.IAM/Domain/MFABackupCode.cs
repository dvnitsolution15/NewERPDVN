using DVN.EOS.SharedKernel.Domain;

namespace DVN.EOS.IAM.Domain;

public class MFABackupCode : Entity<Guid>
{
    public Guid UserId { get; private set; }
    public string CodeHash { get; private set; } = default!;
    public bool IsUsed { get; private set; }
    public DateTimeOffset? UsedAt { get; private set; }

    private MFABackupCode() { }

    public static MFABackupCode Create(Guid userId, string codeHash) =>
        new() { Id = Guid.NewGuid(), UserId = userId, CodeHash = codeHash, IsUsed = false };

    public void MarkUsed()
    {
        IsUsed = true;
        UsedAt = DateTimeOffset.UtcNow;
    }
}
