using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Api.Controllers;

[Route("api/v1/pricing")]
public class PricingController(PricingEngineService engine, EosDbContext db) : BaseApiController
{
    [HttpPost("calculate")]
    public async Task<IActionResult> Calculate([FromBody] PricingRequest req, CancellationToken ct = default)
    {
        if (req.DesignId == Guid.Empty) return BadRequest(new { error = "DesignId required." });
        var result = await engine.CalculateAsync(req.DesignId, req.DomainId, req.MetalId, req.KaratId, req.ToneId, ct);
        if (!result.Success) return BadRequest(new { error = result.Error });
        return ApiOk(result);
    }

    [HttpPost("save")]
    public async Task<IActionResult> CalculateAndSave([FromBody] PricingRequest req, CancellationToken ct = default)
    {
        if (req.DesignId == Guid.Empty) return BadRequest(new { error = "DesignId required." });
        var result = await engine.CalculateAsync(req.DesignId, req.DomainId, req.MetalId, req.KaratId, req.ToneId, ct);
        if (!result.Success) return BadRequest(new { error = result.Error });
        var ids = await engine.SaveToCacheAsync(result, req.DesignId, req.DomainId, req.MetalId, req.KaratId, req.ToneId, ct);
        return ApiOk(new { result, SavedWebPriceIds = ids });
    }

    [HttpGet("cache")]
    public async Task<IActionResult> GetCache([FromQuery] Guid designId, [FromQuery] int domainId = 1, CancellationToken ct = default)
    {
        var prices = await db.MasterWebPrices
            .Where(p => p.DesignId == designId && p.DomainId == domainId && p.IsActive)
            .OrderBy(p => p.GradeId)
            .Select(p => new {
                p.WebPriceId, p.GradeId, p.MetalId, p.KaratId,
                p.MetalWeightGrams, p.MetalPriceINR, p.StonePriceINR,
                p.LabourPriceINR, p.PlatingPriceINR, p.PackingPriceINR,
                p.TotalCostINR, p.MarginPct, p.MarginAmtINR,
                p.FinalPriceINR, p.FinalPriceUSD, p.DollarRateUsed,
                p.KitcoRateUsed, p.RateDate, p.CalculatedAt })
            .ToListAsync(ct);
        return ApiOk(prices);
    }

    [HttpGet("cache/list")]
    public async Task<IActionResult> ListCache([FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
    {
        var total = await db.MasterWebPrices.CountAsync(p => p.IsActive, ct);
        var items = await db.MasterWebPrices.Where(p => p.IsActive)
            .OrderByDescending(p => p.CalculatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new { p.WebPriceId, p.DesignId, p.DomainId, p.GradeId, p.MetalId, p.KaratId, p.FinalPriceINR, p.FinalPriceUSD, p.CalculatedAt })
            .ToListAsync(ct);
        return PagedOk(new DVN.EOS.SharedKernel.Application.PagedResult<object>(items.Cast<object>().ToList(), total, page, pageSize));
    }
}

public record PricingRequest(Guid DesignId, int DomainId = 1, int MetalId = 1, int KaratId = 4, int ToneId = 1);