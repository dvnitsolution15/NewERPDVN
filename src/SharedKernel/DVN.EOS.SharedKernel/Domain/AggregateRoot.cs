using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.SharedKernel.Domain;

public abstract class AggregateRoot<TId> where TId : notnull
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public TId Id { get; protected set; } = default!;
    public TenantId TenantId { get; protected set; } = default!;

    public DateTimeOffset CreatedAt { get; protected set; }
    public UserId CreatedBy { get; protected set; } = default!;
    public DateTimeOffset UpdatedAt { get; protected set; }
    public UserId UpdatedBy { get; protected set; } = default!;

    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public UserId? DeletedBy { get; private set; }

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void RaiseDomainEvent(IDomainEvent domainEvent) =>
        _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();

    protected void SetCreated(UserId createdBy)
    {
        CreatedAt = DateTimeOffset.UtcNow;
        CreatedBy = createdBy;
        UpdatedAt = CreatedAt;
        UpdatedBy = createdBy;
    }

    protected void SetUpdated(UserId updatedBy)
    {
        UpdatedAt = DateTimeOffset.UtcNow;
        UpdatedBy = updatedBy;
    }

    public void SoftDelete(UserId deletedBy)
    {
        IsDeleted = true;
        DeletedAt = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
        SetUpdated(deletedBy);
    }
}
