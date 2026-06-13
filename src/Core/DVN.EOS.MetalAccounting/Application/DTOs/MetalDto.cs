namespace DVN.EOS.MetalAccounting.Application.DTOs;

public record MetalBalanceDto(
    string MetalType,
    decimal Karat,
    string KaratLabel,
    decimal ClosingPureWeightGrams,
    int EntryCount,
    DateTimeOffset? LastEntryAt);

public record MetalLedgerEntryDto(
    Guid EntryId,
    string MetalType,
    decimal Karat,
    string MovementType,
    decimal GrossWeightGrams,
    decimal PureWeightGrams,
    decimal SignedPureWeight,
    string ReferenceType,
    Guid ReferenceId,
    string? Notes,
    DateTimeOffset EntryAt);

public record MetalAuditReportDto(
    string MetalType,
    decimal Karat,
    DateTimeOffset FromDate,
    DateTimeOffset ToDate,
    decimal OpeningPureWeightGrams,
    decimal TotalReceiptsGrams,
    decimal TotalIssuesGrams,
    decimal TotalReturnsGrams,
    decimal TotalRecoveryGrams,
    decimal TotalLossGrams,
    decimal TotalAdjustmentsGrams,
    decimal ClosingPureWeightGrams,
    bool IsBalanced);

public record MetalFixingDto(
    Guid FixingId,
    Guid OrderId,
    string MetalType,
    decimal Karat,
    decimal WeightCommittedGrams,
    string Status,
    DateOnly? FixingDate,
    decimal? FixingRatePerGram,
    decimal? FixedMetalCost,
    DateTimeOffset CreatedAt);
