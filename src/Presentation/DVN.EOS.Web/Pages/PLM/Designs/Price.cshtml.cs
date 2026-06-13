using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.PLM.Designs;

[Authorize]
public class PriceModel(EosDbContext db, PricingEngineService pricingEngine) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public Guid Id { get; set; }

    [BindProperty] public Guid DesignId { get; set; }
    [BindProperty] public int DomainId { get; set; } = 1;
    [BindProperty] public int MetalId { get; set; }
    [BindProperty] public int KaratId { get; set; }
    [BindProperty] public int ToneId { get; set; } = 1;

    public string DesignSKU { get; set; } = string.Empty;
    public string? DesignTitle { get; set; }
    public decimal WaxWeight { get; set; }
    public PricingEngineService.PricingResult? Result { get; set; }

    public List<DomainItem> Domains { get; set; } = new();
    public List<MetalItem> Metals { get; set; } = new();
    public List<KaratItem> Karats { get; set; } = new();
    public List<ToneItem> Tones { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        DesignId = Id;
        await LoadReferenceDataAsync();
        var design = await db.DesignMasters.FindAsync(Id);
        if (design is null) return NotFound();
        DesignSKU  = design.SKUNumber;
        DesignTitle = design.Title;
        WaxWeight  = design.WaxWeight;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var design = await db.DesignMasters.FindAsync(DesignId);
        if (design is null) return NotFound();
        DesignSKU  = design.SKUNumber;
        DesignTitle = design.Title;
        WaxWeight  = design.WaxWeight;
        await LoadReferenceDataAsync();

        if (MetalId <= 0 || KaratId <= 0)
        {
            ModelState.AddModelError(string.Empty, "Please select Metal and Karat.");
            return Page();
        }

        Result = await pricingEngine.CalculateAsync(DesignId, DomainId, MetalId, KaratId, ToneId);
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        var design = await db.DesignMasters.FindAsync(DesignId);
        if (design is null) return NotFound();
        DesignSKU  = design.SKUNumber;
        DesignTitle = design.Title;
        WaxWeight  = design.WaxWeight;
        await LoadReferenceDataAsync();

        var result = await pricingEngine.CalculateAsync(DesignId, DomainId, MetalId, KaratId, ToneId);
        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToPage(new { id = DesignId });
        }

        var ids = await pricingEngine.SaveToCacheAsync(result, DesignId, DomainId, MetalId, KaratId, ToneId);
        TempData["Success"] = $"Saved {ids.Count} price record(s) to Web Price Master cache.";
        Result = result;
        return Page();
    }

    private async Task LoadReferenceDataAsync()
    {
        Domains = (await db.MasterWebsiteDomains.Where(d => d.IsActive).OrderBy(d => d.DomainId)
            .Select(d => new DomainItem(d.DomainId, d.DomainName)).ToListAsync());
        Metals = (await db.MasterMetals.Where(m => m.IsActive).OrderBy(m => m.MetalId)
            .Select(m => new MetalItem(m.MetalId, m.MetalName)).ToListAsync());
        Karats = MetalId > 0
            ? (await db.MasterMetalKarats.Where(k => k.MetalId == MetalId && k.IsActive).OrderBy(k => k.KaratId)
                .Select(k => new KaratItem(k.KaratId, k.KaratName)).ToListAsync())
            : (await db.MasterMetalKarats.Where(k => k.IsActive).OrderBy(k => k.KaratId)
                .Select(k => new KaratItem(k.KaratId, k.KaratName)).ToListAsync());
        Tones = (await db.MasterMetalTones.Where(t => t.IsActive).OrderBy(t => t.ToneId)
            .Select(t => new ToneItem(t.ToneId, t.ToneName)).ToListAsync());
    }

    public record DomainItem(int DomainId, string DomainName);
    public record MetalItem(int MetalId, string MetalName);
    public record KaratItem(int KaratId, string KaratName);
    public record ToneItem(int ToneId, string ToneName);
}
