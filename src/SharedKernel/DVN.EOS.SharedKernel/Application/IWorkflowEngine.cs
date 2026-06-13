using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.SharedKernel.Application;

public record StartWorkflowRequest(
    TenantId TenantId,
    string WorkflowCode,
    string EntityType,
    Guid EntityId,
    UserId InitiatedBy,
    Dictionary<string, string>? Metadata = null);

public record WorkflowStatus(
    Guid InstanceId,
    string Status,
    string CurrentStepName,
    UserId? CurrentAssignee,
    DateTimeOffset SlaDeadline,
    bool IsEscalated);

public interface IWorkflowEngine
{
    Task<Guid> StartAsync(StartWorkflowRequest request, CancellationToken ct = default);
    Task<WorkflowStatus?> GetStatusAsync(Guid instanceId, CancellationToken ct = default);
}
