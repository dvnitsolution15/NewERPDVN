using DVN.EOS.MetalAccounting.Application.DTOs;
using DVN.EOS.MetalAccounting.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.SharedKernel.ValueObjects;
using FluentValidation;

namespace DVN.EOS.MetalAccounting.Application.Commands;

// ── Post Metal Receipt ────────────────────────────────────────
public record PostMetalReceiptCommand(
    string MetalType,
    decimal Karat,
    decimal GrossWeightGrams,
    string ReferenceType,
    Guid ReferenceId,
    string? Notes) : ICommand<MetalLedgerEntryDto>;

public class PostMetalReceiptCommandValidator : AbstractValidator<PostMetalReceiptCommand>
{
    public PostMetalReceiptCommandValidator()
    {
        RuleFor(x => x.MetalType).NotEmpty();
        RuleFor(x => x.Karat).GreaterThan(0).LessThanOrEqualTo(1000);
        RuleFor(x => x.GrossWeightGrams).GreaterThan(0);
    }
}

public class PostMetalReceiptCommandHandler(
    IMetalLedgerRepository metalRepo,
    ICurrentUserService currentUser) : ICommandHandler<PostMetalReceiptCommand, MetalLedgerEntryDto>
{
    public async Task<Result<MetalLedgerEntryDto>> Handle(PostMetalReceiptCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Metal.LedgerReceipt))
            return Result<MetalLedgerEntryDto>.Forbidden();

        if (!Enum.TryParse<MetalType>(cmd.MetalType, true, out var metalType))
            return Result<MetalLedgerEntryDto>.BusinessRuleViolation($"Unknown metal type: {cmd.MetalType}");

        var identity = new MetalIdentity(metalType, cmd.Karat);
        var ledger = await metalRepo.GetOrCreateAsync(identity, currentUser.TenantId, currentUser.UserId, ct);

        var entry = ledger.PostReceipt(cmd.GrossWeightGrams, cmd.ReferenceType, cmd.ReferenceId,
            currentUser.UserId, currentUser.UserId, cmd.Notes);

        await metalRepo.SaveAsync(ledger, ct);
        return Result<MetalLedgerEntryDto>.Success(MapEntry(entry));
    }

    private static MetalLedgerEntryDto MapEntry(MetalLedgerEntry e) => new(
        e.Id, e.MetalType.ToString(), e.Karat, e.MovementType.ToString(),
        e.GrossWeightGrams, e.PureWeightGrams, e.SignedPureWeight,
        e.ReferenceType, e.ReferenceId, e.Notes, e.EntryAt);
}

// ── Post Metal Adjustment ────────────────────────────────────
public record PostMetalAdjustmentCommand(
    string MetalType,
    decimal Karat,
    decimal AdjustmentGrams,
    bool IsDebit,
    string Reason) : ICommand<MetalLedgerEntryDto>;

public class PostMetalAdjustmentCommandHandler(
    IMetalLedgerRepository metalRepo,
    ICurrentUserService currentUser) : ICommandHandler<PostMetalAdjustmentCommand, MetalLedgerEntryDto>
{
    public async Task<Result<MetalLedgerEntryDto>> Handle(PostMetalAdjustmentCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Metal.LedgerAdjust))
            return Result<MetalLedgerEntryDto>.Forbidden();

        if (!Enum.TryParse<MetalType>(cmd.MetalType, true, out var metalType))
            return Result<MetalLedgerEntryDto>.BusinessRuleViolation($"Unknown metal type: {cmd.MetalType}");

        var identity = new MetalIdentity(metalType, cmd.Karat);
        var ledger = await metalRepo.GetByMetalIdentityAsync(identity, currentUser.TenantId, ct);
        if (ledger is null) return Result<MetalLedgerEntryDto>.NotFound("MetalLedger", $"{cmd.MetalType} {cmd.Karat}");

        MetalLedgerEntry entry;
        try
        {
            entry = ledger.PostAdjustment(cmd.AdjustmentGrams, cmd.IsDebit, cmd.Reason,
                currentUser.UserId, currentUser.UserId);
        }
        catch (InvalidOperationException ex) { return Result<MetalLedgerEntryDto>.BusinessRuleViolation(ex.Message); }

        await metalRepo.SaveAsync(ledger, ct);
        return Result<MetalLedgerEntryDto>.Success(new MetalLedgerEntryDto(
            entry.Id, entry.MetalType.ToString(), entry.Karat, entry.MovementType.ToString(),
            entry.GrossWeightGrams, entry.PureWeightGrams, entry.SignedPureWeight,
            entry.ReferenceType, entry.ReferenceId, entry.Notes, entry.EntryAt));
    }
}

// ── Confirm Metal Fixing ──────────────────────────────────────
public record ConfirmMetalFixingCommand(
    Guid FixingId,
    DateOnly FixingDate,
    decimal FixingRatePerGram,
    string FixingCurrency,
    decimal? PreviousEstimatedCost) : ICommand<MetalFixingDto>;

public class ConfirmMetalFixingCommandHandler(
    IMetalFixingRepository fixingRepo,
    ICurrentUserService currentUser) : ICommandHandler<ConfirmMetalFixingCommand, MetalFixingDto>
{
    public async Task<Result<MetalFixingDto>> Handle(ConfirmMetalFixingCommand cmd, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Metal.FixingRecord))
            return Result<MetalFixingDto>.Forbidden();

        var fixing = await fixingRepo.GetByIdAsync(cmd.FixingId, currentUser.TenantId, ct);
        if (fixing is null) return Result<MetalFixingDto>.NotFound("MetalFixing", cmd.FixingId);

        try
        {
            fixing.Fix(cmd.FixingDate, cmd.FixingRatePerGram, cmd.FixingCurrency,
                cmd.PreviousEstimatedCost, currentUser.UserId);
        }
        catch (InvalidOperationException ex) { return Result<MetalFixingDto>.BusinessRuleViolation(ex.Message); }

        await fixingRepo.SaveAsync(fixing, ct);

        return Result<MetalFixingDto>.Success(new MetalFixingDto(
            fixing.Id, fixing.OrderId,
            fixing.MetalIdentity.MetalType.ToString(), fixing.MetalIdentity.Karat,
            fixing.WeightCommittedGrams, fixing.Status.ToString(),
            fixing.FixingDate, fixing.FixingRatePerGram, fixing.FixedMetalCost, fixing.CreatedAt));
    }
}
