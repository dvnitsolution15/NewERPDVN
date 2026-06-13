using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.MES.Domain;

public class RoutingTemplate : AggregateRoot<Guid>
{
    private readonly List<RoutingStage> _stages = new();

    public string RoutingCode { get; private set; } = default!;
    public string RoutingName { get; private set; } = default!;
    public string ProductCategory { get; private set; } = default!;
    public int Version { get; private set; }
    public bool IsCurrent { get; private set; }
    public string? Notes { get; private set; }

    public IReadOnlyList<RoutingStage> Stages => _stages.AsReadOnly();

    private RoutingTemplate() { }

    public static RoutingTemplate Create(
        TenantId tenantId,
        string routingCode,
        string routingName,
        string productCategory,
        UserId createdBy)
    {
        var routing = new RoutingTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            RoutingCode = routingCode,
            RoutingName = routingName,
            ProductCategory = productCategory,
            Version = 1,
            IsCurrent = true
        };
        routing.SetCreated(createdBy);
        return routing;
    }

    public void AddStage(
        string stageCode,
        string stageName,
        int sequence,
        string? workCenterType,
        int standardTimeMinutes,
        bool isQCCheckpoint,
        bool isMandatory,
        bool requiresMoldShot)
    {
        if (_stages.Any(s => s.Sequence == sequence))
            throw new InvalidOperationException($"A stage with sequence {sequence} already exists.");

        _stages.Add(RoutingStage.Create(Id, stageCode, stageName, sequence,
            workCenterType, standardTimeMinutes, isQCCheckpoint, isMandatory, requiresMoldShot));
    }

    public void UpdateStages(IEnumerable<RoutingStage> newStages, UserId updatedBy)
    {
        _stages.Clear();
        _stages.AddRange(newStages);
        SetUpdated(updatedBy);
    }

    public void Supersede() => IsCurrent = false;
}

public class RoutingStage : Entity<Guid>
{
    public Guid RoutingId { get; private set; }
    public string StageCode { get; private set; } = default!;
    public string StageName { get; private set; } = default!;
    public int Sequence { get; private set; }
    public string? WorkCenterType { get; private set; }
    public int StandardTimeMinutes { get; private set; }
    public bool IsQCCheckpoint { get; private set; }
    public bool IsMandatory { get; private set; }
    public bool RequiresMoldShot { get; private set; }

    private RoutingStage() { }

    public static RoutingStage Create(
        Guid routingId,
        string stageCode,
        string stageName,
        int sequence,
        string? workCenterType,
        int standardTimeMinutes,
        bool isQCCheckpoint,
        bool isMandatory,
        bool requiresMoldShot) =>
        new()
        {
            Id = Guid.NewGuid(),
            RoutingId = routingId,
            StageCode = stageCode,
            StageName = stageName,
            Sequence = sequence,
            WorkCenterType = workCenterType,
            StandardTimeMinutes = standardTimeMinutes,
            IsQCCheckpoint = isQCCheckpoint,
            IsMandatory = isMandatory,
            RequiresMoldShot = requiresMoldShot
        };
}
