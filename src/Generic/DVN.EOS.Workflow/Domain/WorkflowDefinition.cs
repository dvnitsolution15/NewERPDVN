using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Workflow.Domain;

public class WorkflowDefinition : AggregateRoot<Guid>
{
    public string WorkflowCode { get; private set; } = default!;
    public string WorkflowName { get; private set; } = default!;
    public string EntityType { get; private set; } = default!;
    public int Version { get; private set; }
    public bool IsCurrent { get; private set; }
    public bool IsActive { get; private set; }

    private WorkflowDefinition() { }

    public static WorkflowDefinition Create(TenantId tenantId, string code, string name, string entityType, UserId createdBy)
    {
        var w = new WorkflowDefinition
        {
            Id = Guid.NewGuid(), TenantId = tenantId, WorkflowCode = code,
            WorkflowName = name, EntityType = entityType, Version = 1, IsCurrent = true, IsActive = true
        };
        w.SetCreated(createdBy);
        return w;
    }
}

public class WorkflowInstance : AggregateRoot<Guid>
{
    public Guid DefinitionId { get; private set; }
    public string EntityType { get; private set; } = default!;
    public Guid EntityId { get; private set; }
    public string Status { get; private set; } = "Running";
    public int CurrentStepSequence { get; private set; }
    public UserId InitiatedBy { get; private set; } = default!;
    public DateTimeOffset InitiatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public string? FinalDecision { get; private set; }

    private WorkflowInstance() { }

    public static WorkflowInstance Start(TenantId tenantId, Guid definitionId, string entityType, Guid entityId, UserId initiatedBy)
    {
        var w = new WorkflowInstance
        {
            Id = Guid.NewGuid(), TenantId = tenantId, DefinitionId = definitionId,
            EntityType = entityType, EntityId = entityId, InitiatedBy = initiatedBy,
            InitiatedAt = DateTimeOffset.UtcNow, CurrentStepSequence = 1, Status = "Running"
        };
        w.SetCreated(initiatedBy);
        return w;
    }

    public void Complete(string decision, UserId completedBy)
    {
        Status = decision; FinalDecision = decision;
        CompletedAt = DateTimeOffset.UtcNow; SetUpdated(completedBy);
    }
}
