using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/masters")]
[Produces("application/json")]
public class MastersController(EosDbContext db) : BaseApiController
{
    // â”€â”€ Categories â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories()
    {
        var data = await db.MasterCategories
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.CategoryName)
            .Select(c => new { c.CategoryId, c.CategoryName, c.DisplayOrder })
            .ToListAsync();
        return Ok(data);
    }

    [HttpGet("categories/{id:int}/subcategories")]
    public async Task<IActionResult> GetSubcategories(int id)
    {
        var data = await db.MasterSubcategories
            .Where(s => s.CategoryId == id && s.IsActive)
            .OrderBy(s => s.DisplayOrder).ThenBy(s => s.SubcategoryName)
            .Select(s => new { s.SubcategoryId, s.CategoryId, s.SubcategoryName, s.DisplayOrder })
            .ToListAsync();
        return Ok(data);
    }

    // â”€â”€ Metals â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [HttpGet("metals")]
    public async Task<IActionResult> GetMetals()
    {
        var data = await db.MasterMetals
            .Where(m => m.IsActive)
            .OrderBy(m => m.MetalId)
            .Select(m => new { m.MetalId, m.MetalName, m.MetalCode })
            .ToListAsync();
        return Ok(data);
    }

    [HttpGet("metals/{metalId:int}/karats")]
    public async Task<IActionResult> GetKarats(int metalId)
    {
        var data = await db.MasterMetalKarats
            .Where(k => k.MetalId == metalId && k.IsActive)
            .OrderBy(k => k.KaratId)
            .Select(k => new { k.KaratId, k.MetalId, k.KaratName, k.KaratValue })
            .ToListAsync();
        return Ok(data);
    }

    [HttpGet("tones")]
    public async Task<IActionResult> GetTones()
    {
        var data = await db.MasterMetalTones
            .Where(t => t.IsActive)
            .OrderBy(t => t.ToneId)
            .Select(t => new { t.ToneId, t.ToneName, t.ColorHex })
            .ToListAsync();
        return Ok(data);
    }

    [HttpGet("metal-chart-values")]
    public async Task<IActionResult> GetMetalChartValues()
    {
        var data = await db.MasterMetalChartValues
            .Where(c => c.IsActive)
            .OrderBy(c => c.MetalId).ThenBy(c => c.KaratId)
            .Select(c => new { c.ChartValueId, c.MetalId, c.KaratId, c.ChartValue, c.Description })
            .ToListAsync();
        return Ok(data);
    }

    // â”€â”€ Metal Rates â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [HttpGet("metal-rates/latest")]
    public async Task<IActionResult> GetLatestMetalRates()
    {
        // Step 1: get max date per metal/karat (EF-translatable)
        var maxDates = await db.MasterDailyMetalRates
            .Where(r => r.IsActive)
            .GroupBy(r => new { r.MetalId, r.KaratId })
            .Select(g => new { g.Key.MetalId, g.Key.KaratId, MaxDate = g.Max(r => r.RateDate) })
            .ToListAsync();

        if (!maxDates.Any()) return ApiOk(new List<object>());

        // Step 2: fetch the actual records for those dates
        var result = new List<object>();
        foreach (var md in maxDates)
        {
            var rate = await db.MasterDailyMetalRates
                .Where(r => r.MetalId == md.MetalId && r.KaratId == md.KaratId
                         && r.RateDate == md.MaxDate && r.IsActive)
                .Select(r => new { r.RateId, r.MetalId, r.KaratId, r.RateDate,
                    r.KitcoRateUSD, r.OunceRate, r.DollarRate, r.RatePerGramINR })
                .FirstOrDefaultAsync();
            if (rate is not null) result.Add(rate);
        }
        return ApiOk(result);
    }

    [HttpPost("metal-rates")]
    public async Task<IActionResult> SaveMetalRate([FromBody] SaveMetalRateRequest req)
    {
        if (req.MetalId <= 0 || req.KaratId <= 0 || req.KitcoRateUSD <= 0 || req.DollarRate <= 0)
            return BadRequest(new { error = "MetalId, KaratId, KitcoRateUSD and DollarRate are required." });

        var today = DateOnly.FromDateTime(DateTime.Today);
        var ounce = req.OunceRate > 0 ? req.OunceRate : 31.1035m;
        var ratePerGram = (req.KitcoRateUSD / ounce) * req.DollarRate;

        var existing = await db.MasterDailyMetalRates
            .FirstOrDefaultAsync(r => r.MetalId == req.MetalId && r.KaratId == req.KaratId && r.RateDate == today);

        if (existing is not null)
        {
            existing.KitcoRateUSD = req.KitcoRateUSD;
            existing.DollarRate = req.DollarRate;
            existing.OunceRate = ounce;
            existing.RatePerGramINR = ratePerGram;
        }
        else
        {
            db.MasterDailyMetalRates.Add(new MasterDailyMetalRate
            {
                MetalId = req.MetalId, KaratId = req.KaratId, RateDate = today,
                KitcoRateUSD = req.KitcoRateUSD, DollarRate = req.DollarRate,
                OunceRate = ounce, RatePerGramINR = ratePerGram,
                IsActive = true, CreatedAt = DateTimeOffset.UtcNow
            });
        }

        await db.SaveChangesAsync();
        return Ok(new { RatePerGramINR = ratePerGram });
    }

    // â”€â”€ Stones â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [HttpGet("stones")]
    public async Task<IActionResult> GetStones()
    {
        var data = await db.MasterStones
            .Where(s => s.IsActive)
            .OrderBy(s => s.StoneId)
            .Select(s => new { s.StoneId, s.StoneName, s.StoneCode, s.IsDefault })
            .ToListAsync();
        return Ok(data);
    }

    [HttpGet("stone-shapes")]
    public async Task<IActionResult> GetStoneShapes()
    {
        var data = await db.MasterStoneShapes
            .Where(s => s.IsActive)
            .OrderBy(s => s.ShapeId)
            .Select(s => new { s.ShapeId, s.ShapeName })
            .ToListAsync();
        return Ok(data);
    }

    [HttpGet("stone-sizes")]
    public async Task<IActionResult> GetStoneSizes()
    {
        var data = await db.MasterStoneSizes
            .Where(s => s.IsActive)
            .OrderBy(s => s.SizeMM)
            .Select(s => new { s.SizeId, s.SizeName, s.SizeMM })
            .ToListAsync();
        return Ok(data);
    }

    [HttpGet("stone-colors")]
    public async Task<IActionResult> GetStoneColors()
    {
        var data = await db.MasterStoneColors
            .Where(c => c.IsActive)
            .OrderBy(c => c.ColorId)
            .Select(c => new { c.ColorId, c.ColorName })
            .ToListAsync();
        return Ok(data);
    }

    [HttpGet("stone-clarity")]
    public async Task<IActionResult> GetStoneClarity()
    {
        var data = await db.MasterStoneClarity
            .Where(c => c.IsActive)
            .OrderBy(c => c.ClarityId)
            .Select(c => new { c.ClarityId, c.ClarityName, c.IsDefault })
            .ToListAsync();
        return Ok(data);
    }

    [HttpGet("stone-prices")]
    public async Task<IActionResult> GetStonePrices(
        [FromQuery] int stoneId = 0, [FromQuery] int shapeId = 0,
        [FromQuery] int colorId = 0, [FromQuery] int clarityId = 0,
        [FromQuery] int domainId = 0, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var query = db.MasterStonePrices.Where(p => p.IsActive);
        if (stoneId > 0) query = query.Where(p => p.StoneId == stoneId);
        if (shapeId > 0) query = query.Where(p => p.ShapeId == shapeId);
        if (colorId > 0) query = query.Where(p => p.ColorId == colorId);
        if (clarityId > 0) query = query.Where(p => p.ClarityId == clarityId);
        if (domainId > 0) query = query.Where(p => p.DomainId == domainId);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(p => p.EffectiveDate)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new
            {
                p.PriceId, p.StoneId, p.ShapeId, p.SizeId, p.ColorId, p.ClarityId,
                p.VendorId, p.DomainId, p.Price, p.PriceCurrency, p.EffectiveDate
            })
            .ToListAsync();

        return Ok(new { Total = total, Page = page, PageSize = pageSize, Items = items });
    }

    [HttpPost("stone-prices")]
    public async Task<IActionResult> AddStonePrice([FromBody] AddStonePriceRequest req)
    {
        if (req.StoneId <= 0 || req.ShapeId <= 0 || req.SizeId <= 0 || req.ColorId <= 0 || req.ClarityId <= 0 || req.Price <= 0)
            return BadRequest(new { error = "All stone dimension fields and price are required." });

        // Deactivate previous
        var existing = await db.MasterStonePrices
            .Where(p => p.StoneId == req.StoneId && p.ShapeId == req.ShapeId && p.SizeId == req.SizeId
                     && p.ColorId == req.ColorId && p.ClarityId == req.ClarityId
                     && p.VendorId == req.VendorId && p.DomainId == req.DomainId && p.IsActive)
            .ToListAsync();
        foreach (var e in existing) e.IsActive = false;

        var entity = new MasterStonePriceMaster
        {
            StoneId = req.StoneId, ShapeId = req.ShapeId, SizeId = req.SizeId,
            ColorId = req.ColorId, ClarityId = req.ClarityId,
            VendorId = req.VendorId > 0 ? req.VendorId : 1,
            DomainId = req.DomainId > 0 ? req.DomainId : 1,
            Price = req.Price, PriceCurrency = req.PriceCurrency ?? "INR",
            EffectiveDate = req.EffectiveDate == default ? DateOnly.FromDateTime(DateTime.Today) : req.EffectiveDate,
            IsActive = true, CreatedAt = DateTimeOffset.UtcNow
        };
        db.MasterStonePrices.Add(entity);
        await db.SaveChangesAsync();
        return StatusCode(201, new { entity.PriceId });
    }

    [HttpPut("stone-prices/{id:int}")]
    public async Task<IActionResult> UpdateStonePrice(int id, [FromBody] UpdateStonePriceRequest req)
    {
        var entity = await db.MasterStonePrices.FindAsync(id);
        if (entity is null) return NotFound(new { error = $"Price {id} not found." });

        if (req.Price > 0) entity.Price = req.Price;
        if (!string.IsNullOrEmpty(req.PriceCurrency)) entity.PriceCurrency = req.PriceCurrency;
        if (req.IsActive.HasValue) entity.IsActive = req.IsActive.Value;

        await db.SaveChangesAsync();
        return Ok(new { entity.PriceId, entity.Price, entity.IsActive });
    }

    // â”€â”€ Grades â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [HttpGet("grades")]
    public async Task<IActionResult> GetGrades()
    {
        var data = await db.MasterGrades
            .Where(g => g.IsActive)
            .OrderBy(g => g.DisplayOrder)
            .Select(g => new { g.GradeId, g.GradeCode, g.GradeName, g.Description })
            .ToListAsync();
        return Ok(data);
    }

    // â”€â”€ Domains â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [HttpGet("domains")]
    public async Task<IActionResult> GetDomains()
    {
        var data = await db.MasterWebsiteDomains
            .Where(d => d.IsActive)
            .OrderBy(d => d.DomainId)
            .Select(d => new { d.DomainId, d.DomainName, d.DomainUrl, d.BuyingUnit })
            .ToListAsync();
        return Ok(data);
    }

    // â”€â”€ Vendors â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [HttpGet("vendors")]
    public async Task<IActionResult> GetVendors()
    {
        var data = await db.MasterStoneVendors
            .Where(v => v.IsActive)
            .OrderBy(v => v.VendorId)
            .Select(v => new { v.VendorId, v.VendorName })
            .ToListAsync();
        return Ok(data);
    }
}

// â”€â”€ Request DTOs â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

public record SaveMetalRateRequest(int MetalId, int KaratId, decimal KitcoRateUSD, decimal DollarRate, decimal OunceRate = 31.1035m);

public record AddStonePriceRequest(
    int StoneId, int ShapeId, int SizeId, int ColorId, int ClarityId,
    int VendorId, int DomainId, decimal Price, string? PriceCurrency, DateOnly EffectiveDate);

public record UpdateStonePriceRequest(decimal Price, string? PriceCurrency, bool? IsActive);

