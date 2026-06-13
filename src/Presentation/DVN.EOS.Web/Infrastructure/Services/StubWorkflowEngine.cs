using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Workflow.Domain;
using DVN.EOS.Web.Infrastructure.Persistence;

namespace DVN.EOS.Web.Infrastructure.Services;

public class StubWorkflowEngine(EosDbContext db, ILogger<StubWorkflowEngine> logger) : IWorkflowEngine
{
    public async Task<Guid> StartAsync(StartWorkflowRequest request, CancellationToken ct = default)
    {
        logger.LogInformation("Workflow started: {Code} for {EntityType} {EntityId}",
            request.WorkflowCode, request.EntityType, request.EntityId);

        var instance = WorkflowInstance.Start(
            request.TenantId, Guid.NewGuid(),
            request.EntityType, request.EntityId, request.InitiatedBy);

        db.WorkflowInstances.Add(instance);
        await db.SaveChangesAsync(ct);
        return instance.Id;
    }

    public async Task<WorkflowStatus?> GetStatusAsync(Guid instanceId, CancellationToken ct = default)
    {
        var inst = await db.WorkflowInstances
            .FindAsync([instanceId], ct);
        if (inst is null) return null;

        return new WorkflowStatus(
            inst.Id,
            inst.Status,
            $"Step {inst.CurrentStepSequence}",
            null,
            DateTimeOffset.UtcNow.AddHours(24),
            false);
    }
}
