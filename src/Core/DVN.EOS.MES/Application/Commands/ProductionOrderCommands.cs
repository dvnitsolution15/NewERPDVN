using DVN.EOS.MES.Application.DTOs;
using DVN.EOS.MES.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using FluentValidation;

namespace DVN.EOS.MES.Application.Commands;

// ── Create Production Order ───────────────────────────────────
public record CreateProductionOrderCommand(
    Guid SalesOrderId,
    Guid? SalesOrderLineId,
    Guid DesignId,
    Guid? BOMId,
    Guid? MoldId,
    Guid RoutingId,
    Guid? BatchId,
    int Quantity,
    DateOnly? TargetStartDate,
    DateOnly? TargetEndDate,
    string Priority,
    decimal EstimatedCost) : ICommand<ProductionOrderDto>;

public class CreateProductionOrderCommandValidator : AbstractValidator<CreateProductionOrderCommand>
{
    public CreateProductionOrderCommandValidator()
    {
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.Priority).Must(p => new[] { "Low", "Normal", "High", "Urgent" }.Contains(p));
    }
}

public class CreateProductionOrderCommandHandler(
    IProductionOrderRepository productionRepo,
    IRoutingRepository routingRepo,
    ISequenceGenerator sequences,
    ICurrentUserService currentUser,
    INotificationService notifications) : ICommandHandler<CreateProductionOrderCommand, ProductionOrderDto>
{
    public async Task<Result<ProductionOrderDto>> Handle(CreateProductionOrderCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.MES.OrdersCreate))
            return Result<ProductionOrderDto>.Forbidden();

        var routing = await routingRepo.GetByIdAsync(cmd.RoutingId, currentUser.TenantId, ct);
        if (routing is null) return Result<ProductionOrderDto>.NotFound("Routing", cmd.RoutingId);

        var poNumber = await sequences.NextAsync(currentUser.TenantId, SequenceCodes.ProductionOrder, ct);

        var stages = routing.Stages
            .OrderBy(s => s.Sequence)
            .Select(s => (s.Id, s.StageCode, s.StageName, s.Sequence, s.StandardTimeMinutes, s.IsQCCheckpoint, s.IsMandatory));

        var order = ProductionOrder.Create(
            currentUser.TenantId, poNumber, cmd.SalesOrderId, cmd.SalesOrderLineId,
            cmd.DesignId, cmd.BOMId, cmd.MoldId, cmd.RoutingId, cmd.BatchId,
            cmd.Quantity, cmd.TargetStartDate, cmd.TargetEndDate, cmd.Priority,
            cmd.EstimatedCost, currentUser.UserId, stages);

        await productionRepo.SaveAsync(order, ct);

        await notifications.SendAsync(new NotificationRequest(
            currentUser.TenantId, "PRODUCTION_ORDER_CREATED", null, null,
            new() { ["PONumber"] = poNumber, ["Quantity"] = cmd.Quantity.ToString() },
            ["InApp"]), ct);

        return Result<ProductionOrderDto>.Success(MapToDto(order));
    }

    private static ProductionOrderDto MapToDto(ProductionOrder o)
    {
        var total = o.JobCards.Count(jc => jc.IsMandatory);
        var done = o.JobCards.Count(jc => jc.IsMandatory && jc.Status == JobCardStatus.Completed);
        return new ProductionOrderDto(
            o.Id, o.PONumber, o.SalesOrderId, o.DesignId, o.Quantity,
            o.OutputQuantity, o.RejectQuantity, o.Priority, o.Status.ToString(),
            o.TargetStartDate, o.TargetEndDate, o.ActualStartDate, o.ActualEndDate,
            o.EstimatedCost, o.ActualCostToDate, total, done,
            total == 0 ? 0 : Math.Round((decimal)done / total * 100, 1), o.CreatedAt);
    }
}

// ── Start Job Card ───────────────────────────────────────────
public record StartJobCardCommand(
    Guid ProductionOrderId,
    Guid JobCardId,
    Guid WorkstationId,
    Guid? MachineId,
    List<Guid> EmployeeIds) : ICommand<JobCardDto>;

public class StartJobCardCommandHandler(
    IProductionOrderRepository productionRepo,
    ICurrentUserService currentUser) : ICommandHandler<StartJobCardCommand, JobCardDto>
{
    public async Task<Result<JobCardDto>> Handle(StartJobCardCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.MES.JobCardsStart))
            return Result<JobCardDto>.Forbidden();

        var order = await productionRepo.GetWithJobCardsAsync(cmd.ProductionOrderId, currentUser.TenantId, ct);
        if (order is null) return Result<JobCardDto>.NotFound("ProductionOrder", cmd.ProductionOrderId);

        try
        {
            var jc = order.StartJobCard(cmd.JobCardId, cmd.WorkstationId, cmd.MachineId,
                cmd.EmployeeIds, currentUser.UserId);
            await productionRepo.SaveAsync(order, ct);
            return Result<JobCardDto>.Success(MapJobCard(jc));
        }
        catch (InvalidOperationException ex) { return Result<JobCardDto>.BusinessRuleViolation(ex.Message); }
    }

    private static JobCardDto MapJobCard(JobCard jc) => new(
        jc.Id, jc.ProductionOrderId, jc.StageName, jc.Sequence,
        jc.WorkstationId, jc.MachineId, jc.Status.ToString(),
        jc.ActualStart, jc.ActualEnd, jc.InputQuantity, jc.OutputQuantity,
        jc.ReworkQuantity, jc.RejectQuantity, jc.MetalIssuedGrams, jc.MetalReturnedGrams,
        jc.StandardTimeMinutes, jc.ActualTimeMinutes, jc.ProductivityRatio,
        jc.IsQCCheckpoint, jc.QCCheckpointPassed,
        jc.Employees.Select(e => new AssignedEmployeeDto(e.EmployeeId, e.IsPrimary)).ToList(),
        jc.WorkerName, jc.Notes, jc.Department, jc.ReceivedDate,
        jc.IssueQuantity, jc.IssueWeightGrams, jc.FindingQuantity, jc.FindingWeightGrams,
        jc.StoneQuantity, jc.StoneWeightCarats, jc.QCOkWeightGrams, jc.QCRejectWeightGrams,
        jc.ScrapWeightGrams, jc.DustWeightGrams, jc.LossWeightGrams);
}

// ── Complete Job Card ────────────────────────────────────────
public record CompleteJobCardCommand(
    Guid ProductionOrderId,
    Guid JobCardId,
    int OutputQuantity,
    int RejectQuantity,
    int ReworkQuantity,
    decimal LaborCost,
    decimal MachineCost) : ICommand<JobCardDto>;

public class CompleteJobCardCommandHandler(
    IProductionOrderRepository productionRepo,
    ICurrentUserService currentUser,
    INotificationService notifications) : ICommandHandler<CompleteJobCardCommand, JobCardDto>
{
    public async Task<Result<JobCardDto>> Handle(CompleteJobCardCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.MES.JobCardsComplete))
            return Result<JobCardDto>.Forbidden();

        var order = await productionRepo.GetWithJobCardsAsync(cmd.ProductionOrderId, currentUser.TenantId, ct);
        if (order is null) return Result<JobCardDto>.NotFound("ProductionOrder", cmd.ProductionOrderId);

        var jc = order.JobCards.FirstOrDefault(j => j.Id == cmd.JobCardId);
        if (jc is null) return Result<JobCardDto>.NotFound("JobCard", cmd.JobCardId);

        try
        {
            order.CompleteJobCard(cmd.JobCardId, cmd.OutputQuantity, cmd.RejectQuantity,
                cmd.ReworkQuantity, cmd.LaborCost, cmd.MachineCost, currentUser.UserId);
        }
        catch (InvalidOperationException ex) { return Result<JobCardDto>.BusinessRuleViolation(ex.Message); }

        await productionRepo.SaveAsync(order, ct);

        if (order.AllJobCardsComplete)
            await notifications.SendAsync(new NotificationRequest(
                order.TenantId, "ALL_JOB_CARDS_COMPLETE", null, null,
                new() { ["PONumber"] = order.PONumber }, ["InApp"]), ct);

        jc = order.JobCards.First(j => j.Id == cmd.JobCardId);
        return Result<JobCardDto>.Success(new JobCardDto(
            jc.Id, jc.ProductionOrderId, jc.StageName, jc.Sequence,
            jc.WorkstationId, jc.MachineId, jc.Status.ToString(),
            jc.ActualStart, jc.ActualEnd, jc.InputQuantity, jc.OutputQuantity,
            jc.ReworkQuantity, jc.RejectQuantity, jc.MetalIssuedGrams, jc.MetalReturnedGrams,
            jc.StandardTimeMinutes, jc.ActualTimeMinutes, jc.ProductivityRatio,
            jc.IsQCCheckpoint, jc.QCCheckpointPassed,
            jc.Employees.Select(e => new AssignedEmployeeDto(e.EmployeeId, e.IsPrimary)).ToList(),
            jc.WorkerName, jc.Notes, jc.Department, jc.ReceivedDate,
            jc.IssueQuantity, jc.IssueWeightGrams, jc.FindingQuantity, jc.FindingWeightGrams,
            jc.StoneQuantity, jc.StoneWeightCarats, jc.QCOkWeightGrams, jc.QCRejectWeightGrams,
            jc.ScrapWeightGrams, jc.DustWeightGrams, jc.LossWeightGrams));
    }
}

// ── Issue Material ───────────────────────────────────────────
public record IssueMaterialCommand(
    Guid ProductionOrderId,
    Guid JobCardId,
    Guid InventoryItemId,
    string MaterialType,
    string? MetalType,
    decimal? Karat,
    decimal QuantityIssued,
    decimal WeightIssuedGrams,
    string FromLocationId,
    decimal UnitCost,
    string CurrencyCode) : ICommand;

public class IssueMaterialCommandHandler(
    IProductionOrderRepository productionRepo,
    ICurrentUserService currentUser) : ICommandHandler<IssueMaterialCommand>
{
    public async Task<Result> Handle(IssueMaterialCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.MES.JobCardsIssueMaterial))
            return Result.Forbidden();

        var order = await productionRepo.GetWithJobCardsAsync(cmd.ProductionOrderId, currentUser.TenantId, ct);
        if (order is null) return Result.NotFound("ProductionOrder", cmd.ProductionOrderId);

        try
        {
            order.RecordMaterialIssue(cmd.JobCardId, cmd.InventoryItemId, cmd.MaterialType,
                cmd.WeightIssuedGrams, cmd.UnitCost, currentUser.UserId);
        }
        catch (InvalidOperationException ex) { return Result.BusinessRuleViolation(ex.Message); }

        await productionRepo.SaveAsync(order, ct);
        return Result.Success();
    }
}

// ── Cancel Production Order ──────────────────────────────────
public record CancelProductionOrderCommand(Guid ProductionOrderId, string Reason) : ICommand;

public class CancelProductionOrderCommandHandler(
    IProductionOrderRepository productionRepo,
    ICurrentUserService currentUser) : ICommandHandler<CancelProductionOrderCommand>
{
    public async Task<Result> Handle(CancelProductionOrderCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.MES.OrdersCancel))
            return Result.Forbidden();

        var order = await productionRepo.GetWithJobCardsAsync(cmd.ProductionOrderId, currentUser.TenantId, ct);
        if (order is null) return Result.NotFound("ProductionOrder", cmd.ProductionOrderId);

        try { order.Cancel(cmd.Reason, currentUser.UserId); }
        catch (InvalidOperationException ex) { return Result.BusinessRuleViolation(ex.Message); }

        await productionRepo.SaveAsync(order, ct);
        return Result.Success();
    }
}
