using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.StonePrices;

public class IndexModel(EosDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)] public int StoneFilter { get; set; }
    [BindProperty(SupportsGet = true)] public int ShapeFilter { get; set; }
    [BindProperty(SupportsGet = true)] public int ColorFilter { get; set; }
    [BindProperty(SupportsGet = true)] public int ClarityFilter { get; set; }
    [BindProperty(SupportsGet = true)] public int DomainFilter { get; set; }

    public List<MasterStonePriceMaster> Prices { get; set; } = new();
    public List<MasterStone> Stones { get; set; } = new();
    public List<MasterStoneShape> Shapes { get; set; } = new();
    public List<MasterStoneSize> Sizes { get; set; } = new();
    public List<MasterStoneColor> Colors { get; set; } = new();
    public List<MasterStoneClarity> Clarity { get; set; } = new();
    public List<MasterStoneVendor> Vendors { get; set; } = new();
    public List<MasterWebsiteDomain> Domains { get; set; } = new();

    public async Task OnGetAsync()
    {
        await LoadLookupsAsync();

        var query = db.MasterStonePrices.AsQueryable();
        if (StoneFilter > 0) query = query.Where(p => p.StoneId == StoneFilter);
        if (ShapeFilter > 0) query = query.Where(p => p.ShapeId == ShapeFilter);
        if (ColorFilter > 0) query = query.Where(p => p.ColorId == ColorFilter);
        if (ClarityFilter > 0) query = query.Where(p => p.ClarityId == ClarityFilter);
        if (DomainFilter > 0) query = query.Where(p => p.DomainId == DomainFilter);

        Prices = await query.OrderByDescending(p => p.EffectiveDate).Take(200).ToListAsync();
    }

    public async Task<IActionResult> OnPostAddPriceAsync(
        int stoneId, int shapeId, int sizeId, int colorId, int clarityId,
        int vendorId, int domainId, decimal price, string priceCurrency, DateOnly effectiveDate)
    {
        if (stoneId <= 0 || shapeId <= 0 || sizeId <= 0 || colorId <= 0 || clarityId <= 0 || price <= 0)
        {
            TempData["Error"] = "All required fields must be filled.";
            return RedirectToPage();
        }

        // Deactivate previous active price for same combination
        var existing = await db.MasterStonePrices
            .Where(p => p.StoneId == stoneId && p.ShapeId == shapeId && p.SizeId == sizeId
                     && p.ColorId == colorId && p.ClarityId == clarityId
                     && p.VendorId == vendorId && p.DomainId == domainId && p.IsActive)
            .ToListAsync();
        foreach (var e in existing) e.IsActive = false;

        db.MasterStonePrices.Add(new MasterStonePriceMaster
        {
            StoneId = stoneId, ShapeId = shapeId, SizeId = sizeId,
            ColorId = colorId, ClarityId = clarityId,
            VendorId = vendorId, DomainId = domainId,
            Price = price, PriceCurrency = priceCurrency,
            EffectiveDate = effectiveDate,
            IsActive = true, CreatedAt = DateTimeOffset.UtcNow
        });

        await db.SaveChangesAsync();
        TempData["Success"] = "Stone price added.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditPriceAsync(int id, decimal price, string priceCurrency, DateOnly effectiveDate)
    {
        var e = await db.MasterStonePrices.FindAsync(id);
        if (e == null) { TempData["Error"] = "Price record not found."; return RedirectToPage(); }
        if (price <= 0) { TempData["Error"] = "Price must be greater than zero."; return RedirectToPage(); }

        e.Price = price;
        e.PriceCurrency = priceCurrency;
        e.EffectiveDate = effectiveDate;
        await db.SaveChangesAsync();
        TempData["Success"] = "Stone price updated.";
        return RedirectToPage(new { StoneFilter, ShapeFilter, ColorFilter, ClarityFilter, DomainFilter });
    }

    public async Task<IActionResult> OnPostTogglePriceAsync(int id)
    {
        var e = await db.MasterStonePrices.FindAsync(id);
        if (e != null)
        {
            e.IsActive = !e.IsActive;
            await db.SaveChangesAsync();
            TempData["Success"] = $"Stone price {(e.IsActive ? "activated" : "deactivated")}.";
        }
        return RedirectToPage(new { StoneFilter, ShapeFilter, ColorFilter, ClarityFilter, DomainFilter });
    }

    private async Task LoadLookupsAsync()
    {
        Stones = await db.MasterStones.Where(s => s.IsActive).OrderBy(s => s.StoneName).ToListAsync();
        Shapes = await db.MasterStoneShapes.Where(s => s.IsActive).OrderBy(s => s.ShapeName).ToListAsync();
        Sizes = await db.MasterStoneSizes.Where(s => s.IsActive).OrderBy(s => s.SizeMM).ToListAsync();
        Colors = await db.MasterStoneColors.Where(c => c.IsActive).OrderBy(c => c.ColorName).ToListAsync();
        Clarity = await db.MasterStoneClarity.Where(c => c.IsActive).OrderBy(c => c.ClarityId).ToListAsync();
        Vendors = await db.MasterStoneVendors.Where(v => v.IsActive).OrderBy(v => v.VendorId).ToListAsync();
        Domains = await db.MasterWebsiteDomains.Where(d => d.IsActive).OrderBy(d => d.DomainId).ToListAsync();
    }
}
