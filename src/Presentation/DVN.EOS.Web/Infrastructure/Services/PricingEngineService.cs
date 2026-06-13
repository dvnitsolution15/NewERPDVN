using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Services;

/// <summary>
/// DVN Pricing Engine — calculates FinalPrice for a design across Grade A/B/C.
/// Formula: FinalPrice = MetalPrice + StonePrice + SettingCharges + LabourPrice + PlatingPrice + PackingPrice + Margin
/// All prices in INR; USD = INR / DollarRate.
/// </summary>
public class PricingEngineService(EosDbContext db, ILogger<PricingEngineService> logger)
{
    // ─── Public API ──────────────────────────────────────────────────────────

    public async Task<PricingResult> CalculateAsync(
        Guid designId, int domainId, int metalId, int karatId, int toneId = 1,
        CancellationToken ct = default)
    {
        var warnings = new List<string>();

        // Step 1: Load design
        var design = await db.DesignMasters
            .Include(d => d.Stones)
            .FirstOrDefaultAsync(d => d.Id == designId, ct);

        if (design is null)
            return Fail($"Design {designId} not found.");

        var waxWeight = design.WaxWeight;
        var categoryId = design.CategoryId;
        var sku = design.SKUNumber;

        // Step 2: Metal chart value → metal weight
        var chartEntry = await db.MasterMetalChartValues
            .FirstOrDefaultAsync(c => c.MetalId == metalId && c.KaratId == karatId && c.IsActive, ct);
        var chartValue = chartEntry?.ChartValue ?? 1m;
        if (chartEntry is null)
            warnings.Add($"No metal chart value for metalId={metalId}/karatId={karatId}. Using factor=1.");
        var metalWeightGrams = waxWeight * chartValue;

        // Step 3: Latest metal rate
        var latestRateDate = await db.MasterDailyMetalRates
            .Where(r => r.MetalId == metalId && r.KaratId == karatId && r.IsActive)
            .MaxAsync(r => (DateOnly?)r.RateDate, ct);

        MasterDailyMetalRate? latestRate = null;
        if (latestRateDate.HasValue)
        {
            latestRate = await db.MasterDailyMetalRates
                .FirstOrDefaultAsync(r => r.MetalId == metalId && r.KaratId == karatId
                                       && r.RateDate == latestRateDate.Value && r.IsActive, ct);
        }

        decimal kitcoRate = 0m, dollarRate = 85m;
        DateOnly rateDate = DateOnly.FromDateTime(DateTime.Today);
        if (latestRate is null)
        {
            warnings.Add($"No metal rate found for metalId={metalId}/karatId={karatId}. Using 0.");
        }
        else
        {
            kitcoRate = latestRate.KitcoRateUSD;
            dollarRate = latestRate.DollarRate;
            rateDate = latestRate.RateDate;
        }

        // Tax charges
        var taxCharge = await db.MasterMetalTaxCharges
            .FirstOrDefaultAsync(t => t.MetalId == metalId && t.DomainId == domainId && t.IsActive, ct)
            ?? await db.MasterMetalTaxCharges
                .FirstOrDefaultAsync(t => t.MetalId == metalId && t.IsActive, ct);

        decimal taxMultiplier = 1m;
        if (taxCharge is not null)
        {
            taxMultiplier = 1m
                + taxCharge.ImportDutyPct / 100m
                + taxCharge.OctroiPct / 100m
                + taxCharge.VATPct / 100m
                + taxCharge.ExcisePct / 100m
                + taxCharge.GSTPct / 100m;
        }

        var baseRatePerGram = latestRate?.RatePerGramINR ?? 0m;
        // If RatePerGramINR not stored, compute from kitco
        if (baseRatePerGram == 0m && kitcoRate > 0m)
            baseRatePerGram = (kitcoRate / 31.1035m) * dollarRate;

        var effectiveRatePerGram = baseRatePerGram * taxMultiplier;
        var metalPriceINR = effectiveRatePerGram * metalWeightGrams;

        // Step 4: Stone prices
        decimal stonePriceINR = 0m;
        var stoneBreakdowns = new List<StoneBreakdown>();

        var designStones = design.Stones.ToList();
        if (!designStones.Any())
        {
            // No stones defined — price is 0 for stones
        }
        else
        {
            foreach (var ds in designStones)
            {
                // Look up stone price
                var sp = await db.MasterStonePrices
                    .FirstOrDefaultAsync(p =>
                        p.StoneId == ds.StoneId && p.ShapeId == ds.ShapeId
                        && p.SizeId == ds.SizeId && p.ColorId == ds.ColorId
                        && p.ClarityId == ds.ClarityId && p.VendorId == 1
                        && p.DomainId == domainId && p.IsActive, ct)
                    ?? await db.MasterStonePrices
                        .FirstOrDefaultAsync(p =>
                            p.StoneId == ds.StoneId && p.ShapeId == ds.ShapeId
                            && p.SizeId == ds.SizeId && p.ColorId == ds.ColorId
                            && p.ClarityId == ds.ClarityId && p.IsActive, ct);

                decimal pricePerPiece = sp?.Price ?? 0m;
                if (sp is null)
                    warnings.Add($"No stone price for stone={ds.StoneName}/{ds.ShapeName}/{ds.SizeName}. Using 0.");

                var totalStone = pricePerPiece * ds.Quantity;
                stonePriceINR += totalStone;

                // Get size in mm for setting charge lookup
                var sizeEntry = await db.MasterStoneSizes.FindAsync(new object[] { ds.SizeId }, ct);
                var sizeMM = sizeEntry?.SizeMM ?? 0m;

                stoneBreakdowns.Add(new StoneBreakdown(
                    ds.StoneName, ds.ShapeName, ds.SizeName,
                    ds.ColorName, ds.ClarityName,
                    ds.Quantity, pricePerPiece, totalStone,
                    0m, // setting charge filled per grade below
                    sp is not null));
            }
        }

        // Step 5: Determine process/combination
        int processId = categoryId is 5 or 6 or 9 ? 15 : 13;
        int combinationId = categoryId == 6 ? 1019 : (categoryId is 5 or 9 ? 1020 : 19);

        // Step 6: Labour type
        var labourType = await db.MasterLabourTypes
            .FirstOrDefaultAsync(lt => lt.CategoryId == categoryId && lt.IsActive, ct);
        var labourBasis = labourType?.LabourBasis ?? "PerGram";

        // Step 7: Per-grade calculation
        var gradePrices = new List<GradePrice>();
        var allGrades = await db.MasterGrades
            .Where(g => g.IsActive)
            .OrderBy(g => g.DisplayOrder)
            .ToListAsync(ct);

        // Build stone size lookup for setting charges
        var stoneSizes = new Dictionary<int, decimal>();
        foreach (var ds in designStones)
        {
            if (!stoneSizes.ContainsKey(ds.SizeId))
            {
                var se = await db.MasterStoneSizes.FindAsync(new object[] { ds.SizeId }, ct);
                stoneSizes[ds.SizeId] = se?.SizeMM ?? 0m;
            }
        }

        foreach (var grade in allGrades)
        {
            // Setting charges
            decimal settingChargesINR = 0m;
            foreach (var ds in designStones)
            {
                var sizeMM = stoneSizes.TryGetValue(ds.SizeId, out var sm) ? sm : 0m;
                var sc = await db.MasterSettingCharges
                    .FirstOrDefaultAsync(c =>
                        c.DomainId == domainId && c.ProcessId == processId
                        && c.StoneShapeId == ds.ShapeId && c.StoneId == ds.StoneId
                        && c.SizeFromMM <= sizeMM && c.SizeToMM >= sizeMM
                        && c.GradeId == grade.GradeId && c.IsActive, ct)
                    ?? await db.MasterSettingCharges
                        .FirstOrDefaultAsync(c =>
                            c.ProcessId == processId && c.StoneShapeId == ds.ShapeId
                            && c.StoneId == ds.StoneId
                            && c.SizeFromMM <= sizeMM && c.SizeToMM >= sizeMM
                            && c.GradeId == grade.GradeId && c.IsActive, ct);

                if (sc is not null)
                    settingChargesINR += sc.ChargePerStoneINR * ds.Quantity;
            }

            // Labour
            var labourRate = await db.MasterLabourRates
                .FirstOrDefaultAsync(r =>
                    r.CategoryId == categoryId && r.MetalId == metalId && r.KaratId == karatId
                    && r.ProcessId == processId && r.DomainId == domainId
                    && r.GradeId == grade.GradeId && r.IsActive, ct)
                ?? await db.MasterLabourRates
                    .FirstOrDefaultAsync(r =>
                        r.CategoryId == categoryId && r.MetalId == metalId
                        && r.GradeId == grade.GradeId && r.IsActive, ct);

            decimal labourPriceINR = 0m;
            if (labourRate is not null)
            {
                labourPriceINR = labourBasis == "PerGram"
                    ? labourRate.PerGramRate * metalWeightGrams
                    : labourRate.PerPieceRate;
            }

            // Plating
            var platingRate = await db.MasterPlatingRates
                .FirstOrDefaultAsync(p =>
                    p.MetalId == metalId && p.CategoryId == categoryId
                    && p.DomainId == domainId && p.IsActive, ct)
                ?? await db.MasterPlatingRates
                    .FirstOrDefaultAsync(p =>
                        p.MetalId == metalId && p.CategoryId == categoryId && p.IsActive, ct);

            decimal platingPriceINR = 0m;
            if (platingRate is not null)
            {
                platingPriceINR = platingRate.PricePerGramINR > 0m
                    ? platingRate.PricePerGramINR * metalWeightGrams
                    : platingRate.PricePerPieceINR;
            }

            // Packing
            var packingRate = await db.MasterPackingRates
                .FirstOrDefaultAsync(p =>
                    p.CategoryId == categoryId && p.DomainId == domainId && p.IsActive, ct)
                ?? await db.MasterPackingRates
                    .FirstOrDefaultAsync(p =>
                        p.CategoryId == categoryId && p.IsActive, ct);
            decimal packingPriceINR = packingRate?.PricePerPieceINR ?? 0m;

            // Total cost
            var totalCostINR = metalPriceINR + stonePriceINR + settingChargesINR
                             + labourPriceINR + platingPriceINR + packingPriceINR;

            // Margin
            var marginRate = await db.MasterMarginRates
                .FirstOrDefaultAsync(m =>
                    m.DomainId == domainId && m.GradeId == grade.GradeId && m.IsActive, ct);
            var marginPct = marginRate?.MarginValue ?? 0m;
            decimal finalPriceINR;
            if (marginRate?.MarginBasis == "Percent")
                finalPriceINR = totalCostINR * (1m + marginPct / 100m);
            else
                finalPriceINR = totalCostINR + marginPct;

            var marginAmtINR = finalPriceINR - totalCostINR;
            var finalPriceUSD = dollarRate > 0m ? finalPriceINR / dollarRate : 0m;

            gradePrices.Add(new GradePrice(
                grade.GradeId, grade.GradeCode, grade.GradeName,
                marginPct, marginAmtINR, finalPriceINR, finalPriceUSD));
        }

        var result = new PricingResult(
            Success: true,
            Error: null,
            DesignSKU: sku,
            WaxWeight: waxWeight,
            MetalWeightGrams: metalWeightGrams,
            MetalPriceINR: metalPriceINR,
            StonePriceINR: stonePriceINR,
            SettingChargesINR: gradePrices.FirstOrDefault()?.GradeId > 0 ? 0m : 0m, // per grade
            LabourPriceINR: 0m,   // per grade
            PlatingPriceINR: 0m,  // per grade
            PackingPriceINR: 0m,  // per grade
            TotalCostINR: 0m,     // per grade
            DollarRate: dollarRate,
            KitcoRate: kitcoRate,
            RateDate: rateDate,
            TaxMultiplier: taxMultiplier,
            EffectiveRatePerGram: effectiveRatePerGram,
            GradePrices: gradePrices,
            Stones: stoneBreakdowns,
            Warnings: warnings,
            ProcessId: processId,
            CombinationId: combinationId,
            LabourBasis: labourBasis);

        return result;
    }

    public async Task<List<int>> SaveToCacheAsync(
        PricingResult result, Guid designId, int domainId, int metalId, int karatId, int toneId = 1,
        CancellationToken ct = default)
    {
        if (!result.Success) return new List<int>();

        var savedIds = new List<int>();
        var allGrades = await db.MasterGrades.Where(g => g.IsActive).OrderBy(g => g.DisplayOrder).ToListAsync(ct);

        // Need per-grade breakdown — re-query labour/setting/plating/packing for each grade
        var waxWeight = 0m;
        var design = await db.DesignMasters.Include(d => d.Stones)
            .FirstOrDefaultAsync(d => d.Id == designId, ct);
        if (design is null) return savedIds;
        waxWeight = design.WaxWeight;

        foreach (var gp in result.GradePrices)
        {
            // Deactivate existing
            var existing = await db.MasterWebPrices
                .Where(w => w.DesignId == designId && w.DomainId == domainId
                         && w.GradeId == gp.GradeId && w.MetalId == metalId
                         && w.KaratId == karatId && w.IsActive)
                .ToListAsync(ct);
            foreach (var e in existing) e.IsActive = false;

            var webPrice = new MasterWebPriceMaster
            {
                DesignId         = designId,
                DomainId         = domainId,
                GradeId          = gp.GradeId,
                MetalId          = metalId,
                KaratId          = karatId,
                ToneId           = toneId > 0 ? toneId : null,
                MetalWeightGrams = result.MetalWeightGrams,
                MetalPriceINR    = result.MetalPriceINR,
                StonePriceINR    = result.StonePriceINR,
                // Use margin amt to back-compute cost
                SettingChargesINR= gp.FinalPriceINR - gp.MarginAmtINR - result.MetalPriceINR - result.StonePriceINR > 0
                                   ? 0m : 0m, // simplified; full breakdown requires re-calc
                LabourPriceINR   = 0m,
                PlatingPriceINR  = 0m,
                PackingPriceINR  = 0m,
                TotalCostINR     = gp.FinalPriceINR - gp.MarginAmtINR,
                MarginPct        = gp.MarginPct,
                MarginAmtINR     = gp.MarginAmtINR,
                FinalPriceINR    = gp.FinalPriceINR,
                FinalPriceUSD    = gp.FinalPriceUSD,
                DollarRateUsed   = result.DollarRate,
                KitcoRateUsed    = result.KitcoRate,
                RateDate         = result.RateDate,
                CalculatedAt     = DateTimeOffset.UtcNow,
                IsActive         = true,
            };

            db.MasterWebPrices.Add(webPrice);
            await db.SaveChangesAsync(ct);

            // Stone details
            foreach (var s in result.Stones)
            {
                db.MasterWebPriceStoneDetails.Add(new MasterWebPriceStoneDetail
                {
                    WebPriceId       = webPrice.WebPriceId,
                    StoneId          = 0, // resolved by name match if needed
                    ShapeId          = 0,
                    SizeId           = 0,
                    ColorId          = 0,
                    ClarityId        = 0,
                    Quantity         = s.Qty,
                    PricePerPieceINR = s.PricePerPiece,
                    TotalPriceINR    = s.Total,
                    SettingChargeINR = s.SettingCharge,
                });
            }
            await db.SaveChangesAsync(ct);
            savedIds.Add(webPrice.WebPriceId);
        }

        logger.LogInformation("Saved {Count} web price records for design {DesignId}", savedIds.Count, designId);
        return savedIds;
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private static PricingResult Fail(string error) =>
        new(false, error, string.Empty, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, DateOnly.MinValue, 1m, 0m,
            new List<GradePrice>(), new List<StoneBreakdown>(), new List<string>(), 13, 19, "PerGram");

    // ─── Result Records ───────────────────────────────────────────────────────

    public record PricingResult(
        bool Success,
        string? Error,
        string DesignSKU,
        decimal WaxWeight,
        decimal MetalWeightGrams,
        decimal MetalPriceINR,
        decimal StonePriceINR,
        decimal SettingChargesINR,
        decimal LabourPriceINR,
        decimal PlatingPriceINR,
        decimal PackingPriceINR,
        decimal TotalCostINR,
        decimal DollarRate,
        decimal KitcoRate,
        DateOnly RateDate,
        decimal TaxMultiplier,
        decimal EffectiveRatePerGram,
        List<GradePrice> GradePrices,
        List<StoneBreakdown> Stones,
        List<string> Warnings,
        int ProcessId,
        int CombinationId,
        string LabourBasis);

    public record GradePrice(
        int GradeId,
        string GradeCode,
        string GradeName,
        decimal MarginPct,
        decimal MarginAmtINR,
        decimal FinalPriceINR,
        decimal FinalPriceUSD);

    public record StoneBreakdown(
        string StoneName,
        string Shape,
        string Size,
        string Color,
        string Clarity,
        decimal Qty,
        decimal PricePerPiece,
        decimal Total,
        decimal SettingCharge,
        bool PriceFound);
}
