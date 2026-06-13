using CostingAggregate = DVN.EOS.Costing.Domain.Costing;
using DVN.EOS.Costing.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.SharedKernel.ValueObjects;
using FluentValidation;

namespace DVN.EOS.Costing.Application.Commands;

// ── Create Costing ────────────────────────────────────────────
public record CreateCostingCommand(Guid? RFQId, Guid? DesignId) : ICommand<CostingDto>;

public class CreateCostingCommandHandler(
    ICostingRepository costingRepo,
    ICurrentUserService currentUser,
    ISequenceGenerator sequences) : ICommandHandler<CreateCostingCommand, CostingDto>
{
    public async Task<Result<CostingDto>> Handle(CreateCostingCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Costing.CostingsCreate))
            return Result<CostingDto>.Forbidden();

        var number = await sequences.NextAsync(currentUser.TenantId, "COST", ct);
        var costing = Domain.Costing.Create(currentUser.TenantId, number, cmd.RFQId, cmd.DesignId, currentUser.UserId);
        await costingRepo.SaveAsync(costing, ct);
        return Result<CostingDto>.Success(ToDto(costing));
    }

    private static CostingDto ToDto(Domain.Costing c) => new(
        c.Id, c.CostingNumber, c.RFQId, c.DesignId, c.CurrentVersionNumber,
        c.Status.ToString(), null, c.CreatedAt);
}

// ── Save Costing Version ──────────────────────────────────────
public record SaveCostingVersionCommand(
    Guid CostingId,
    int Quantity,
    decimal SellingPrice,
    string SellingCurrency,
    decimal TargetMarginPct,
    decimal MinimumMarginPct,
    List<CostComponentInput> Components) : ICommand<CostingDto>;

public record CostComponentInput(
    string ComponentType,
    string Description,
    decimal? Quantity,
    string? UOM,
    decimal? UnitRate,
    decimal TotalAmount,
    string CurrencyCode,
    decimal? BaseEquivalentAmount,
    string? Notes,
    int Sequence);

public class SaveCostingVersionCommandValidator : AbstractValidator<SaveCostingVersionCommand>
{
    public SaveCostingVersionCommandValidator()
    {
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.SellingPrice).GreaterThan(0);
        RuleFor(x => x.SellingCurrency).NotEmpty().Length(3);
    }
}

public class SaveCostingVersionCommandHandler(
    ICostingRepository costingRepo,
    ICurrentUserService currentUser,
    INotificationService notifications) : ICommandHandler<SaveCostingVersionCommand, CostingDto>
{
    public async Task<Result<CostingDto>> Handle(SaveCostingVersionCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Costing.CostingsEdit))
            return Result<CostingDto>.Forbidden();

        var costing = await costingRepo.GetByIdAsync(cmd.CostingId, currentUser.TenantId, ct);
        if (costing is null) return Result<CostingDto>.NotFound("Costing", cmd.CostingId);

        var sellingPrice = new Money(cmd.SellingPrice, cmd.SellingCurrency);
        var components = cmd.Components.Select(c =>
        {
            if (!Enum.TryParse<ComponentType>(c.ComponentType, true, out var type))
                type = ComponentType.Other;
            return CostComponent.Create(
                Guid.Empty, type, c.Description, c.Quantity, c.UOM, c.UnitRate,
                c.TotalAmount, c.CurrencyCode, c.BaseEquivalentAmount, null, c.Notes, c.Sequence);
        }).ToList();

        // Use a dummy metal rate snapshot
        var rateSnapshot = MetalRateSnapshot.CreateFromFeed(
            currentUser.TenantId, "Gold", 750, 5250, "USD");

        try
        {
            var version = costing.SaveVersion(
                cmd.Quantity, sellingPrice, components, rateSnapshot,
                cmd.TargetMarginPct, cmd.MinimumMarginPct, currentUser.UserId);

            await costingRepo.SaveAsync(costing, ct);

            if (version.MarginStatus == MarginStatus.Red)
            {
                await notifications.SendAsync(new NotificationRequest(
                    currentUser.TenantId, "MARGIN_BELOW_THRESHOLD", null, null,
                    new() {
                        ["CostingNumber"] = costing.CostingNumber,
                        ["MarginPct"] = version.GrossMarginPct.ToString("F2"),
                        ["MinMarginPct"] = cmd.MinimumMarginPct.ToString("F2")
                    },
                    ["InApp"]), ct);
            }

            return Result<CostingDto>.Success(ToDto(costing, version));
        }
        catch (InvalidOperationException ex)
        {
            return Result<CostingDto>.BusinessRuleViolation(ex.Message);
        }
    }

    private static CostingDto ToDto(Domain.Costing c, CostingVersion v) => new(
        c.Id, c.CostingNumber, c.RFQId, c.DesignId, c.CurrentVersionNumber,
        c.Status.ToString(),
        new CostingVersionSummary(v.VersionNumber, v.TotalCost, v.SellingPriceAmount,
            v.SellingCurrency, v.GrossMarginPct, v.MarginStatus.ToString()),
        c.CreatedAt);
}

// ── Submit for Approval ───────────────────────────────────────
public record SubmitCostingCommand(Guid CostingId) : ICommand;

public class SubmitCostingCommandHandler(
    ICostingRepository costingRepo,
    ICurrentUserService currentUser,
    INotificationService notifications,
    IWorkflowEngine workflowEngine) : ICommandHandler<SubmitCostingCommand>
{
    public async Task<Result> Handle(SubmitCostingCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Costing.CostingsEdit))
            return Result.Forbidden();

        var costing = await costingRepo.GetByIdAsync(cmd.CostingId, currentUser.TenantId, ct);
        if (costing is null) return Result.NotFound("Costing", cmd.CostingId);

        try { costing.Submit(currentUser.UserId); }
        catch (InvalidOperationException ex) { return Result.BusinessRuleViolation(ex.Message); }

        await costingRepo.SaveAsync(costing, ct);

        // Start approval workflow
        await workflowEngine.StartAsync(new StartWorkflowRequest(
            currentUser.TenantId, "COSTING_APPROVAL", "Costing",
            costing.Id, currentUser.UserId), ct);

        return Result.Success();
    }
}

// ── Approve Costing ───────────────────────────────────────────
public record ApproveCostingCommand(Guid CostingId) : ICommand<CostingDto>;

public class ApproveCostingCommandHandler(
    ICostingRepository costingRepo,
    ICurrentUserService currentUser,
    INotificationService notifications) : ICommandHandler<ApproveCostingCommand, CostingDto>
{
    public async Task<Result<CostingDto>> Handle(ApproveCostingCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Costing.CostingsApprove))
            return Result<CostingDto>.Forbidden();

        var costing = await costingRepo.GetByIdAsync(cmd.CostingId, currentUser.TenantId, ct);
        if (costing is null) return Result<CostingDto>.NotFound("Costing", cmd.CostingId);

        try { costing.Approve(currentUser.UserId); }
        catch (InvalidOperationException ex) { return Result<CostingDto>.BusinessRuleViolation(ex.Message); }

        await costingRepo.SaveAsync(costing, ct);

        await notifications.SendAsync(new NotificationRequest(
            currentUser.TenantId, "COSTING_APPROVED", null, null,
            new() { ["CostingNumber"] = costing.CostingNumber },
            ["InApp"]), ct);

        return Result<CostingDto>.Success(ToDto(costing));
    }

    private static CostingDto ToDto(Domain.Costing c) => new(
        c.Id, c.CostingNumber, c.RFQId, c.DesignId, c.CurrentVersionNumber,
        c.Status.ToString(), null, c.CreatedAt);
}

// ── Reject Costing ────────────────────────────────────────────
public record RejectCostingCommand(Guid CostingId, string Reason) : ICommand;

public class RejectCostingCommandHandler(
    ICostingRepository costingRepo,
    ICurrentUserService currentUser) : ICommandHandler<RejectCostingCommand>
{
    public async Task<Result> Handle(RejectCostingCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Costing.CostingsReject))
            return Result.Forbidden();

        var costing = await costingRepo.GetByIdAsync(cmd.CostingId, currentUser.TenantId, ct);
        if (costing is null) return Result.NotFound("Costing", cmd.CostingId);

        try { costing.Reject(cmd.Reason, currentUser.UserId); }
        catch (InvalidOperationException ex) { return Result.BusinessRuleViolation(ex.Message); }

        await costingRepo.SaveAsync(costing, ct);
        return Result.Success();
    }
}

// ── DTOs ──────────────────────────────────────────────────────
public record CostingDto(
    Guid CostingId,
    string CostingNumber,
    Guid? RFQId,
    Guid? DesignId,
    int CurrentVersion,
    string Status,
    CostingVersionSummary? ActiveVersion,
    DateTimeOffset CreatedAt);

public record CostingVersionSummary(
    int VersionNumber,
    decimal TotalCost,
    decimal SellingPrice,
    string Currency,
    decimal GrossMarginPct,
    string MarginStatus);
