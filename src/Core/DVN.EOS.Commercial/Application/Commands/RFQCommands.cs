using DVN.EOS.Commercial.Application.DTOs;
using DVN.EOS.Commercial.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using FluentValidation;

namespace DVN.EOS.Commercial.Application.Commands;

// ── Create RFQ ───────────────────────────────────────────────
public record CreateRFQCommand(
    string Title,
    string? Description,
    Guid? CustomerId,
    string? ProspectName,
    string Source,
    string? ProductCategory,
    int? QuantityRequired,
    decimal? TargetPrice,
    string? TargetCurrency,
    DateOnly? RequiredByDate) : ICommand<RFQDto>;

public class CreateRFQCommandValidator : AbstractValidator<CreateRFQCommand>
{
    public CreateRFQCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Source).NotEmpty();
    }
}

public class CreateRFQCommandHandler(
    IRFQRepository rfqRepo,
    ISequenceGenerator sequences,
    ICurrentUserService currentUser,
    INotificationService notifications) : ICommandHandler<CreateRFQCommand, RFQDto>
{
    public async Task<Result<RFQDto>> Handle(CreateRFQCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Commercial.RFQCreate))
            return Result<RFQDto>.Forbidden();

        var number = await sequences.NextAsync(currentUser.TenantId, SequenceCodes.RFQ, ct);

        var rfq = RFQ.Create(
            currentUser.TenantId, number, cmd.Title, cmd.Description,
            cmd.CustomerId, cmd.ProspectName, cmd.Source, cmd.ProductCategory,
            cmd.QuantityRequired, cmd.TargetPrice, cmd.TargetCurrency,
            cmd.RequiredByDate, currentUser.UserId);

        await rfqRepo.SaveAsync(rfq, ct);

        await notifications.SendAsync(new NotificationRequest(
            currentUser.TenantId, "RFQ_RECEIVED",
            null, null,
            new() { ["RFQNumber"] = number, ["Source"] = cmd.Source, ["Title"] = cmd.Title },
            ["InApp"]), ct);

        return Result<RFQDto>.Success(MapToDto(rfq));
    }

    private static RFQDto MapToDto(RFQ r) => new(
        r.Id, r.RFQNumber, r.CustomerId, r.ProspectName, r.Source, r.Title,
        r.Description, r.ProductCategory, r.QuantityRequired, r.TargetPrice,
        r.TargetCurrency, r.RequiredByDate, r.AssignedTo?.Value, r.CostingId,
        r.QuotationId, r.PIId, r.SalesOrderId, r.Status.ToString(),
        r.CreatedAt, r.NegotiationRounds.Count);
}

// ── Assign RFQ ───────────────────────────────────────────────
public record AssignRFQCommand(Guid RFQId, Guid AssignedTo) : ICommand;

public class AssignRFQCommandHandler(
    IRFQRepository rfqRepo,
    ICurrentUserService currentUser) : ICommandHandler<AssignRFQCommand>
{
    public async Task<Result> Handle(AssignRFQCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Commercial.RFQAssign))
            return Result.Forbidden();

        var rfq = await rfqRepo.GetByIdAsync(cmd.RFQId, currentUser.TenantId, ct);
        if (rfq is null) return Result.NotFound("RFQ", cmd.RFQId);

        try { rfq.Assign(new(cmd.AssignedTo), currentUser.UserId); }
        catch (InvalidOperationException ex) { return Result.BusinessRuleViolation(ex.Message); }

        await rfqRepo.SaveAsync(rfq, ct);
        return Result.Success();
    }
}

// ── Mark Lost ────────────────────────────────────────────────
public record MarkRFQLostCommand(Guid RFQId, string Reason) : ICommand;

public class MarkRFQLostCommandHandler(
    IRFQRepository rfqRepo,
    ICurrentUserService currentUser) : ICommandHandler<MarkRFQLostCommand>
{
    public async Task<Result> Handle(MarkRFQLostCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Commercial.RFQMarkLost))
            return Result.Forbidden();

        var rfq = await rfqRepo.GetByIdAsync(cmd.RFQId, currentUser.TenantId, ct);
        if (rfq is null) return Result.NotFound("RFQ", cmd.RFQId);

        try { rfq.MarkLost(cmd.Reason, currentUser.UserId); }
        catch (InvalidOperationException ex) { return Result.BusinessRuleViolation(ex.Message); }

        await rfqRepo.SaveAsync(rfq, ct);
        return Result.Success();
    }
}

// ── Record Negotiation ───────────────────────────────────────
public record RecordNegotiationCommand(
    Guid RFQId,
    decimal DVNOfferedPrice,
    decimal? CustomerCounterPrice,
    string CurrencyCode,
    string? Notes,
    Guid? RevisedCostingId) : ICommand;

public class RecordNegotiationCommandHandler(
    IRFQRepository rfqRepo,
    ICurrentUserService currentUser) : ICommandHandler<RecordNegotiationCommand>
{
    public async Task<Result> Handle(RecordNegotiationCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Commercial.RFQCreate))
            return Result.Forbidden();

        var rfq = await rfqRepo.GetByIdAsync(cmd.RFQId, currentUser.TenantId, ct);
        if (rfq is null) return Result.NotFound("RFQ", cmd.RFQId);

        try
        {
            rfq.RecordNegotiation(cmd.DVNOfferedPrice, cmd.CustomerCounterPrice,
                cmd.CurrencyCode, cmd.Notes, cmd.RevisedCostingId, currentUser.UserId);
        }
        catch (InvalidOperationException ex) { return Result.BusinessRuleViolation(ex.Message); }

        await rfqRepo.SaveAsync(rfq, ct);
        return Result.Success();
    }
}
