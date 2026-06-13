using DVN.EOS.MES.Domain.Events;
using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.MES.Domain;

public class ProductionOrder : AggregateRoot<Guid>
{
    private readonly List<JobCard> _jobCards = new();

    public string PONumber { get; private set; } = default!;
    public Guid SalesOrderId { get; private set; }
    public Guid? SalesOrderLineId { get; private set; }
    public Guid DesignId { get; private set; }
    public Guid? BOMId { get; private set; }
    public Guid? MoldId { get; private set; }
    public Guid RoutingId { get; private set; }
    public Guid? BatchId { get; private set; }
    public int Quantity { get; private set; }
    public int OutputQuantity { get; private set; }
    public int RejectQuantity { get; private set; }
    public string Priority { get; private set; } = "Normal";
    public ProductionOrderStatus Status { get; private set; }
    public DateOnly? TargetStartDate { get; private set; }
    public DateOnly? TargetEndDate { get; private set; }
    public DateOnly? ActualStartDate { get; private set; }
    public DateOnly? ActualEndDate { get; private set; }
    public UserId? AssignedProductionManagerId { get; private set; }
    public decimal EstimatedCost { get; private set; }
    public decimal ActualCostToDate { get; private set; }
    public string? HoldReason { get; private set; }
    public string? CancellationReason { get; private set; }
    public string? Notes { get; private set; }

    public IReadOnlyList<JobCard> JobCards => _jobCards.AsReadOnly();

    public JobCard? CurrentJobCard => _jobCards
        .OrderBy(jc => jc.Sequence)
        .FirstOrDefault(jc => jc.Status is JobCardStatus.Pending or JobCardStatus.InProgress);

    public bool AllJobCardsComplete =>
        _jobCards.Where(jc => jc.IsMandatory).All(jc => jc.Status == JobCardStatus.Completed);

    private ProductionOrder() { }

    public static ProductionOrder Create(
        TenantId tenantId,
        string poNumber,
        Guid salesOrderId,
        Guid? salesOrderLineId,
        Guid designId,
        Guid? bomId,
        Guid? moldId,
        Guid routingId,
        Guid? batchId,
        int quantity,
        DateOnly? targetStartDate,
        DateOnly? targetEndDate,
        string priority,
        decimal estimatedCost,
        UserId createdBy,
        IEnumerable<(Guid StageId, string StageCode, string StageName, int Sequence, int StandardTimeMinutes, bool IsQCCheckpoint, bool IsMandatory)> stages)
    {
        var order = new ProductionOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            PONumber = poNumber,
            SalesOrderId = salesOrderId,
            SalesOrderLineId = salesOrderLineId,
            DesignId = designId,
            BOMId = bomId,
            MoldId = moldId,
            RoutingId = routingId,
            BatchId = batchId,
            Quantity = quantity,
            Priority = priority,
            Status = ProductionOrderStatus.Pending,
            TargetStartDate = targetStartDate,
            TargetEndDate = targetEndDate,
            EstimatedCost = estimatedCost
        };
        order.SetCreated(createdBy);

        // Create job cards for each routing stage
        foreach (var stage in stages.OrderBy(s => s.Sequence))
        {
            order._jobCards.Add(JobCard.Create(
                order.Id, tenantId, stage.StageId, stage.StageName, stage.Sequence,
                stage.StandardTimeMinutes, stage.IsQCCheckpoint, stage.IsMandatory));
        }

        order.RaiseDomainEvent(new ProductionOrderCreatedEvent(tenantId, order.Id, salesOrderId));
        return order;
    }

    public void GenerateJobCards(
        IEnumerable<(Guid StageId, string StageName, int Sequence, int StandardTimeMinutes, bool IsQCCheckpoint, bool IsMandatory)> stages,
        UserId by)
    {
        if (_jobCards.Any())
            throw new InvalidOperationException("Job cards already exist for this order.");

        foreach (var stage in stages.OrderBy(s => s.Sequence))
        {
            _jobCards.Add(JobCard.Create(
                Id, TenantId, stage.StageId, stage.StageName, stage.Sequence,
                stage.StandardTimeMinutes, stage.IsQCCheckpoint, stage.IsMandatory));
        }
        SetUpdated(by);
    }

    public void Schedule(
        DateOnly targetStartDate,
        DateOnly targetEndDate,
        string priority,
        UserId? assignedManager,
        UserId scheduledBy)
    {
        EnsureStatus(ProductionOrderStatus.Pending);
        TargetStartDate = targetStartDate;
        TargetEndDate = targetEndDate;
        Priority = priority;
        AssignedProductionManagerId = assignedManager;
        Status = ProductionOrderStatus.Scheduled;
        SetUpdated(scheduledBy);
    }

    public JobCard StartJobCard(Guid jobCardId, Guid workstationId, Guid? machineId,
        IEnumerable<Guid> employeeIds, UserId startedBy)
    {
        var jobCard = GetJobCard(jobCardId);

        // Ensure previous mandatory stages are complete
        var prevMandatory = _jobCards
            .Where(jc => jc.IsMandatory && jc.Sequence < jobCard.Sequence)
            .OrderByDescending(jc => jc.Sequence)
            .FirstOrDefault();

        if (prevMandatory is not null && prevMandatory.Status != JobCardStatus.Completed)
            throw new InvalidOperationException(
                $"Previous mandatory stage '{prevMandatory.StageName}' must be completed first.");

        jobCard.Start(workstationId, machineId, employeeIds, startedBy);

        if (Status == ProductionOrderStatus.Scheduled || Status == ProductionOrderStatus.Pending)
        {
            Status = ProductionOrderStatus.InProgress;
            ActualStartDate = DateOnly.FromDateTime(DateTime.UtcNow);
            RaiseDomainEvent(new ProductionOrderStartedEvent(TenantId, Id, DateTimeOffset.UtcNow));
        }

        SetUpdated(startedBy);
        RaiseDomainEvent(new JobCardStartedEvent(TenantId, jobCardId, Id,
            jobCard.StageName, employeeIds.ToList().AsReadOnly()));
        return jobCard;
    }

    public void CompleteJobCard(
        Guid jobCardId,
        int outputQty,
        int rejectQty,
        int reworkQty,
        decimal laborCost,
        decimal machineCost,
        UserId completedBy)
    {
        var jobCard = GetJobCard(jobCardId);
        jobCard.Complete(outputQty, rejectQty, reworkQty, completedBy);

        OutputQuantity += outputQty;
        RejectQuantity += rejectQty;
        ActualCostToDate += laborCost + machineCost;
        SetUpdated(completedBy);

        RaiseDomainEvent(new JobCardCompletedEvent(TenantId, jobCardId, Id,
            jobCard.StageName, outputQty, rejectQty,
            jobCard.ActualTimeMinutes ?? 0, laborCost, machineCost));

        if (AllJobCardsComplete)
        {
            Status = ProductionOrderStatus.AwaitingQC;
            RaiseDomainEvent(new AllJobCardsCompletedEvent(TenantId, Id));
        }
    }

    public void RecordMaterialIssue(
        Guid jobCardId,
        Guid inventoryItemId,
        string materialType,
        decimal weightGrams,
        decimal unitCost,
        UserId issuedBy)
    {
        var jobCard = GetJobCard(jobCardId);
        if (jobCard.Status != JobCardStatus.InProgress)
            throw new InvalidOperationException("Material can only be issued to an active job card.");

        ActualCostToDate += unitCost * weightGrams;
        SetUpdated(issuedBy);
        RaiseDomainEvent(new MaterialIssuedToJobCardEvent(TenantId, jobCardId, Id,
            inventoryItemId, materialType, weightGrams));
    }

    public void MarkQCPassed(UserId updatedBy)
    {
        EnsureStatus(ProductionOrderStatus.AwaitingQC, ProductionOrderStatus.QCInProgress);
        Status = ProductionOrderStatus.QCPassed;
        ActualEndDate = DateOnly.FromDateTime(DateTime.UtcNow);
        SetUpdated(updatedBy);
        RaiseDomainEvent(new ProductionOrderQCPassedEvent(TenantId, Id, SalesOrderId));
    }

    public void MarkQCFailed(IReadOnlyList<string> defectTypes, UserId updatedBy)
    {
        EnsureStatus(ProductionOrderStatus.AwaitingQC, ProductionOrderStatus.QCInProgress);
        Status = ProductionOrderStatus.QCFailed;
        SetUpdated(updatedBy);
        RaiseDomainEvent(new ProductionOrderQCFailedEvent(TenantId, Id, defectTypes));
    }

    public void Complete(UserId completedBy)
    {
        EnsureStatus(ProductionOrderStatus.QCPassed);
        Status = ProductionOrderStatus.Completed;
        SetUpdated(completedBy);
        RaiseDomainEvent(new ProductionOrderCompletedEvent(
            TenantId, Id, SalesOrderId, OutputQuantity, ActualCostToDate));
    }

    public void PlaceOnHold(string reason, UserId heldBy)
    {
        if (Status is ProductionOrderStatus.Completed or ProductionOrderStatus.Cancelled)
            throw new InvalidOperationException($"Cannot hold a {Status} production order.");
        HoldReason = reason;
        Status = ProductionOrderStatus.OnHold;
        SetUpdated(heldBy);
    }

    public void ReleaseHold(UserId releasedBy)
    {
        EnsureStatus(ProductionOrderStatus.OnHold);
        HoldReason = null;
        Status = ProductionOrderStatus.InProgress;
        SetUpdated(releasedBy);
    }

    public void Cancel(string reason, UserId cancelledBy)
    {
        if (Status is ProductionOrderStatus.Completed or ProductionOrderStatus.Cancelled)
            throw new InvalidOperationException($"Cannot cancel a {Status} production order.");
        Status = ProductionOrderStatus.Cancelled;
        CancellationReason = reason;
        SetUpdated(cancelledBy);
    }

    private JobCard GetJobCard(Guid jobCardId) =>
        _jobCards.FirstOrDefault(jc => jc.Id == jobCardId)
        ?? throw new InvalidOperationException($"Job card {jobCardId} not found on this production order.");

    private void EnsureStatus(params ProductionOrderStatus[] validStatuses)
    {
        if (!validStatuses.Contains(Status))
            throw new InvalidOperationException(
                $"Action not valid when production order is in '{Status}' status.");
    }
}

public enum ProductionOrderStatus
{
    Pending, Scheduled, InProgress, PartiallyComplete,
    AwaitingQC, QCInProgress, QCPassed, QCFailed,
    ReworkInProgress, Completed, OnHold, Cancelled, Scrapped
}
