using DVN.EOS.Costing.Application.Commands;
using DVN.EOS.Costing.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;

namespace DVN.EOS.Costing.Application.Queries;

public record GetCostingByIdQuery(Guid CostingId) : IQuery<CostingDto>;

public class GetCostingByIdQueryHandler(
    ICostingRepository costingRepo,
    ICurrentUserService currentUser) : IQueryHandler<GetCostingByIdQuery, CostingDto>
{
    public async Task<Result<CostingDto>> Handle(GetCostingByIdQuery query, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Costing.CostingsView))
            return Result<CostingDto>.Forbidden();

        var costing = await costingRepo.GetByIdAsync(query.CostingId, currentUser.TenantId, ct);
        if (costing is null) return Result<CostingDto>.NotFound("Costing", query.CostingId);

        var active = costing.ActiveVersion;
        return Result<CostingDto>.Success(new CostingDto(
            costing.Id, costing.CostingNumber, costing.RFQId, costing.DesignId,
            costing.CurrentVersionNumber, costing.Status.ToString(),
            active is null ? null : new CostingVersionSummary(
                active.VersionNumber, active.TotalCost, active.SellingPriceAmount,
                active.SellingCurrency, active.GrossMarginPct, active.MarginStatus.ToString()),
            costing.CreatedAt));
    }
}

public record GetMetalRatesQuery : IQuery<List<MetalRateDto>>;
public record MetalRateDto(string MetalType, decimal Karat, string KaratLabel, decimal SpotRatePerGram, string Currency, bool IsOverridden, DateTimeOffset SnapshotAt);

public class GetMetalRatesQueryHandler(
    ICostingRepository costingRepo,
    ICurrentUserService currentUser) : IQueryHandler<GetMetalRatesQuery, List<MetalRateDto>>
{
    public async Task<Result<List<MetalRateDto>>> Handle(GetMetalRatesQuery query, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.Costing.RatesView))
            return Result<List<MetalRateDto>>.Forbidden();

        var rates = await costingRepo.GetCurrentRatesAsync(currentUser.TenantId, ct);
        return Result<List<MetalRateDto>>.Success(
            rates.Select(r => new MetalRateDto(
                r.MetalType, r.Karat,
                r.MetalType switch {
                    "Gold" => r.Karat switch { 999.9m or 999m => "24K Gold", 916m => "22K Gold", 750m => "18K Gold", 585m => "14K Gold", _ => $"{r.Karat}K Gold" },
                    "Silver" => $"{r.Karat}‰ Silver",
                    _ => $"{r.MetalType} {r.Karat}‰"
                },
                r.SpotRatePerGram, r.RateCurrency, r.IsOverridden, r.SnapshotAt))
            .ToList());
    }
}
