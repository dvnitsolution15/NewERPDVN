using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.Stones;

public class IndexModel(EosDbContext db) : PageModel
{
    public List<MasterStone> Stones { get; set; } = new();
    public List<MasterStoneShape> Shapes { get; set; } = new();
    public List<MasterStoneSize> Sizes { get; set; } = new();
    public List<MasterStoneColor> Colors { get; set; } = new();
    public List<MasterStoneClarity> Clarity { get; set; } = new();

    public async Task OnGetAsync()
    {
        Stones = await db.MasterStones.OrderBy(s => s.StoneId).ToListAsync();
        Shapes = await db.MasterStoneShapes.OrderBy(s => s.ShapeId).ToListAsync();
        Sizes = await db.MasterStoneSizes.OrderBy(s => s.SizeId).ToListAsync();
        Colors = await db.MasterStoneColors.OrderBy(c => c.ColorId).ToListAsync();
        Clarity = await db.MasterStoneClarity.OrderBy(c => c.ClarityId).ToListAsync();
    }

    // ── Add handlers ─────────────────────────────────────────────────
    public async Task<IActionResult> OnPostAddStoneAsync(string stoneName, string? stoneCode, bool isDefault = false)
    {
        if (string.IsNullOrWhiteSpace(stoneName)) { TempData["Error"] = "Stone name required."; return RedirectToPage(); }
        db.MasterStones.Add(new MasterStone { StoneName = stoneName.Trim(), StoneCode = stoneCode?.Trim().ToUpper(), IsDefault = isDefault, IsActive = true });
        await db.SaveChangesAsync();
        TempData["Success"] = $"Stone '{stoneName}' added.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddShapeAsync(string shapeName)
    {
        if (string.IsNullOrWhiteSpace(shapeName)) { TempData["Error"] = "Shape name required."; return RedirectToPage(); }
        db.MasterStoneShapes.Add(new MasterStoneShape { ShapeName = shapeName.Trim(), IsActive = true });
        await db.SaveChangesAsync();
        TempData["Success"] = $"Shape '{shapeName}' added.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddSizeAsync(string sizeName, decimal? sizeMM)
    {
        if (string.IsNullOrWhiteSpace(sizeName)) { TempData["Error"] = "Size name required."; return RedirectToPage(); }
        db.MasterStoneSizes.Add(new MasterStoneSize { SizeName = sizeName.Trim(), SizeMM = sizeMM, IsActive = true });
        await db.SaveChangesAsync();
        TempData["Success"] = $"Size '{sizeName}' added.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddColorAsync(string colorName)
    {
        if (string.IsNullOrWhiteSpace(colorName)) { TempData["Error"] = "Color name required."; return RedirectToPage(); }
        db.MasterStoneColors.Add(new MasterStoneColor { ColorName = colorName.Trim(), IsActive = true });
        await db.SaveChangesAsync();
        TempData["Success"] = $"Color '{colorName}' added.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddClarityAsync(string clarityName, bool clarityIsDefault = false)
    {
        if (string.IsNullOrWhiteSpace(clarityName)) { TempData["Error"] = "Clarity name required."; return RedirectToPage(); }
        db.MasterStoneClarity.Add(new MasterStoneClarity { ClarityName = clarityName.Trim(), IsDefault = clarityIsDefault, IsActive = true });
        await db.SaveChangesAsync();
        TempData["Success"] = $"Clarity '{clarityName}' added.";
        return RedirectToPage();
    }

    // ── Edit handlers ─────────────────────────────────────────────────
    public async Task<IActionResult> OnPostEditStoneAsync(int id, string stoneName, string? stoneCode, bool stoneIsDefault)
    {
        var e = await db.MasterStones.FindAsync(id);
        if (e == null) { TempData["Error"] = "Not found."; return RedirectToPage(); }
        e.StoneName = stoneName.Trim();
        e.StoneCode = stoneCode?.Trim().ToUpper();
        e.IsDefault = stoneIsDefault;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Stone '{stoneName}' updated.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditShapeAsync(int id, string shapeName)
    {
        var e = await db.MasterStoneShapes.FindAsync(id);
        if (e == null) { TempData["Error"] = "Not found."; return RedirectToPage(); }
        e.ShapeName = shapeName.Trim();
        await db.SaveChangesAsync();
        TempData["Success"] = $"Shape '{shapeName}' updated.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditSizeAsync(int id, string sizeName, decimal? sizeMM)
    {
        var e = await db.MasterStoneSizes.FindAsync(id);
        if (e == null) { TempData["Error"] = "Not found."; return RedirectToPage(); }
        e.SizeName = sizeName.Trim();
        e.SizeMM = sizeMM;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Size '{sizeName}' updated.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditColorAsync(int id, string colorName)
    {
        var e = await db.MasterStoneColors.FindAsync(id);
        if (e == null) { TempData["Error"] = "Not found."; return RedirectToPage(); }
        e.ColorName = colorName.Trim();
        await db.SaveChangesAsync();
        TempData["Success"] = $"Color '{colorName}' updated.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditClarityAsync(int id, string clarityName, bool clarityIsDefault)
    {
        var e = await db.MasterStoneClarity.FindAsync(id);
        if (e == null) { TempData["Error"] = "Not found."; return RedirectToPage(); }
        e.ClarityName = clarityName.Trim();
        e.IsDefault = clarityIsDefault;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Clarity '{clarityName}' updated.";
        return RedirectToPage();
    }

    // ── Toggle handlers ───────────────────────────────────────────────
    public async Task<IActionResult> OnPostToggleStoneAsync(int id)
    {
        var e = await db.MasterStones.FindAsync(id);
        if (e != null) { e.IsActive = !e.IsActive; await db.SaveChangesAsync(); TempData["Success"] = $"Stone '{e.StoneName}' {(e.IsActive ? "activated" : "deactivated")}."; }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleShapeAsync(int id)
    {
        var e = await db.MasterStoneShapes.FindAsync(id);
        if (e != null) { e.IsActive = !e.IsActive; await db.SaveChangesAsync(); TempData["Success"] = $"Shape '{e.ShapeName}' {(e.IsActive ? "activated" : "deactivated")}."; }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleSizeAsync(int id)
    {
        var e = await db.MasterStoneSizes.FindAsync(id);
        if (e != null) { e.IsActive = !e.IsActive; await db.SaveChangesAsync(); TempData["Success"] = $"Size '{e.SizeName}' {(e.IsActive ? "activated" : "deactivated")}."; }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleColorAsync(int id)
    {
        var e = await db.MasterStoneColors.FindAsync(id);
        if (e != null) { e.IsActive = !e.IsActive; await db.SaveChangesAsync(); TempData["Success"] = $"Color '{e.ColorName}' {(e.IsActive ? "activated" : "deactivated")}."; }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleClarityAsync(int id)
    {
        var e = await db.MasterStoneClarity.FindAsync(id);
        if (e != null) { e.IsActive = !e.IsActive; await db.SaveChangesAsync(); TempData["Success"] = $"Clarity '{e.ClarityName}' {(e.IsActive ? "activated" : "deactivated")}."; }
        return RedirectToPage();
    }
}
