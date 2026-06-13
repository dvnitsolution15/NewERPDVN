using DVN.EOS.Costing.Domain;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Services.Inventory;

public record CeilingCheckResult(
    bool Passed,
    decimal PurchaseCostPerUnit,
    decimal CeilingPerUnit,
    decimal OveragePerUnit,
    string Currency,
    string? OverrideReason = null);

public interface ICostCeilingService
{
    /// <summary>
    /// Checks whether the purchase unit cost exceeds the annexure cost ceiling for the given PI line.
    /// Returns Passed=true if cost is at or below ceiling, or if no annexure exists.
    /// </summary>
    Task<CeilingCheckResult> CheckAsync(int piLineId, decimal purchaseUnitCost, string purchaseCurrency,
        TenantId tenantId, CancellationToken ct = default);
}

public class CostCeilingService(EosDbContext db) : ICostCeilingService
{
    public async Task<CeilingCheckResult> CheckAsync(int piLineId, decimal purchaseUnitCost,
        string purchaseCurrency, TenantId tenantId, CancellationToken ct = default)
    {
        var components = await db.PILineAnnexures
            .Where(a => a.PILineId == piLineId && a.TenantId == tenantId)
            .ToListAsync(ct);

        if (!components.Any())
            // No annexure → no ceiling defined → pass by default
            return new CeilingCheckResult(true, purchaseUnitCost, 0, 0, purchaseCurrency);

        var ceilingCurrency = components.First().CostCurrency;
        var ceiling = PILineAnnexure.ComputeCeilingPerPc(components);

        // Normalise currency: if currencies differ, get exchange rate
        var cost = purchaseUnitCost;
        if (!string.Equals(purchaseCurrency, ceilingCurrency, StringComparison.OrdinalIgnoreCase))
        {
            var rate = await db.ExchangeRates
                .Where(r => r.FromCurrency == purchaseCurrency && r.ToCurrency == ceilingCurrency)
                .OrderByDescending(r => r.RateDate)
                .Select(r => r.Rate)
                .FirstOrDefaultAsync(ct);
            if (rate > 0) cost = purchaseUnitCost * rate;
        }

        var overage = cost - ceiling;
        var passed = cost <= ceiling;
        return new CeilingCheckResult(passed, cost, ceiling, passed ? 0 : overage, ceilingCurrency);
    }
}
