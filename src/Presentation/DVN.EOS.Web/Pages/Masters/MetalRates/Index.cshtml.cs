using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.MetalRates;

public class IndexModel(EosDbContext db) : PageModel
{
    public List<MasterMetal> Metals { get; set; } = new();
    public List<MasterMetalKarat> Karats { get; set; } = new();
    public List<MasterDailyMetalRate> Rates { get; set; } = new();

    public async Task OnGetAsync()
    {
        Metals = await db.MasterMetals.Where(m => m.IsActive).OrderBy(m => m.MetalId).ToListAsync();
        Karats = await db.MasterMetalKarats.Where(k => k.IsActive).OrderBy(k => k.MetalId).ThenBy(k => k.KaratId).ToListAsync();
        Rates = await db.MasterDailyMetalRates
            .OrderByDescending(r => r.RateDate).ThenBy(r => r.MetalId)
            .Take(100)
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostSaveRateAsync(
        int metalId, int karatId,
        decimal kitcoRateUSD, decimal dollarRate, decimal ounceRate)
    {
        if (metalId <= 0 || karatId <= 0 || kitcoRateUSD <= 0 || dollarRate <= 0)
        {
            TempData["Error"] = "All fields are required.";
            return RedirectToPage();
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        var ratePerGram = ounceRate > 0 ? (kitcoRateUSD / ounceRate) * dollarRate : 0;

        // If today's rate already exists for this metal/karat, update it
        var existing = await db.MasterDailyMetalRates
            .FirstOrDefaultAsync(r => r.MetalId == metalId && r.KaratId == karatId && r.RateDate == today);

        if (existing is not null)
        {
            existing.KitcoRateUSD = kitcoRateUSD;
            existing.DollarRate = dollarRate;
            existing.OunceRate = ounceRate;
            existing.RatePerGramINR = ratePerGram;
        }
        else
        {
            db.MasterDailyMetalRates.Add(new MasterDailyMetalRate
            {
                MetalId = metalId,
                KaratId = karatId,
                RateDate = today,
                KitcoRateUSD = kitcoRateUSD,
                DollarRate = dollarRate,
                OunceRate = ounceRate,
                RatePerGramINR = ratePerGram,
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow
            });
        }

        await db.SaveChangesAsync();
        TempData["Success"] = $"Rate saved. Rate/gram INR = {ratePerGram:N4}";
        return RedirectToPage();
    }
}
