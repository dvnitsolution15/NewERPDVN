using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.Metals;

public class IndexModel(EosDbContext db) : PageModel
{
    public List<MasterMetal> Metals { get; set; } = new();
    public List<MasterMetalKarat> Karats { get; set; } = new();
    public List<MasterMetalTone> Tones { get; set; } = new();
    public List<MasterMetalChartValue> ChartValues { get; set; } = new();

    public async Task OnGetAsync()
    {
        Metals = await db.MasterMetals.OrderBy(m => m.MetalId).ToListAsync();
        Karats = await db.MasterMetalKarats.OrderBy(k => k.MetalId).ThenBy(k => k.KaratId).ToListAsync();
        Tones = await db.MasterMetalTones.OrderBy(t => t.ToneId).ToListAsync();
        ChartValues = await db.MasterMetalChartValues.OrderBy(c => c.MetalId).ThenBy(c => c.KaratId).ToListAsync();
    }

    // ── Add handlers ─────────────────────────────────────────────────
    public async Task<IActionResult> OnPostAddMetalAsync(string metalName, string? metalCode)
    {
        if (string.IsNullOrWhiteSpace(metalName)) { TempData["Error"] = "Metal name required."; return RedirectToPage(); }
        db.MasterMetals.Add(new MasterMetal { MetalName = metalName.Trim(), MetalCode = metalCode?.Trim().ToUpper(), IsActive = true });
        await db.SaveChangesAsync();
        TempData["Success"] = $"Metal '{metalName}' added.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddKaratAsync(int metalId, string karatName, decimal karatValue)
    {
        if (metalId <= 0 || string.IsNullOrWhiteSpace(karatName)) { TempData["Error"] = "Metal and karat name required."; return RedirectToPage(); }
        db.MasterMetalKarats.Add(new MasterMetalKarat { MetalId = metalId, KaratName = karatName.Trim(), KaratValue = karatValue, IsActive = true });
        await db.SaveChangesAsync();
        TempData["Success"] = $"Karat '{karatName}' added.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddToneAsync(string toneName, string? colorHex)
    {
        if (string.IsNullOrWhiteSpace(toneName)) { TempData["Error"] = "Tone name required."; return RedirectToPage(); }
        db.MasterMetalTones.Add(new MasterMetalTone { ToneName = toneName.Trim(), ColorHex = colorHex?.Trim(), IsActive = true });
        await db.SaveChangesAsync();
        TempData["Success"] = $"Tone '{toneName}' added.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddChartValueAsync(int cvMetalId, int cvKaratId, decimal chartValue, string? cvDescription)
    {
        if (cvMetalId <= 0 || cvKaratId <= 0) { TempData["Error"] = "Metal and karat required."; return RedirectToPage(); }
        if (await db.MasterMetalChartValues.AnyAsync(c => c.MetalId == cvMetalId && c.KaratId == cvKaratId)) { TempData["Error"] = "Chart value for this metal/karat already exists."; return RedirectToPage(); }
        db.MasterMetalChartValues.Add(new MasterMetalChartValue { MetalId = cvMetalId, KaratId = cvKaratId, ChartValue = chartValue, Description = cvDescription?.Trim(), IsActive = true });
        await db.SaveChangesAsync();
        TempData["Success"] = "Chart value added.";
        return RedirectToPage();
    }

    // ── Edit handlers ─────────────────────────────────────────────────
    public async Task<IActionResult> OnPostEditMetalAsync(int id, string metalName, string? metalCode)
    {
        var e = await db.MasterMetals.FindAsync(id);
        if (e == null) { TempData["Error"] = "Not found."; return RedirectToPage(); }
        e.MetalName = metalName.Trim();
        e.MetalCode = metalCode?.Trim().ToUpper();
        await db.SaveChangesAsync();
        TempData["Success"] = $"Metal '{metalName}' updated.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditKaratAsync(int id, string karatName, decimal karatValue)
    {
        var e = await db.MasterMetalKarats.FindAsync(id);
        if (e == null) { TempData["Error"] = "Not found."; return RedirectToPage(); }
        e.KaratName = karatName.Trim();
        e.KaratValue = karatValue;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Karat '{karatName}' updated.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditToneAsync(int id, string toneName, string? colorHex)
    {
        var e = await db.MasterMetalTones.FindAsync(id);
        if (e == null) { TempData["Error"] = "Not found."; return RedirectToPage(); }
        e.ToneName = toneName.Trim();
        e.ColorHex = colorHex?.Trim();
        await db.SaveChangesAsync();
        TempData["Success"] = $"Tone '{toneName}' updated.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditChartValueAsync(int id, decimal chartValue, string? cvDescription)
    {
        var e = await db.MasterMetalChartValues.FindAsync(id);
        if (e == null) { TempData["Error"] = "Not found."; return RedirectToPage(); }
        e.ChartValue = chartValue;
        e.Description = cvDescription?.Trim();
        await db.SaveChangesAsync();
        TempData["Success"] = "Chart value updated.";
        return RedirectToPage();
    }

    // ── Toggle handlers ───────────────────────────────────────────────
    public async Task<IActionResult> OnPostToggleMetalAsync(int id)
    {
        var e = await db.MasterMetals.FindAsync(id);
        if (e != null) { e.IsActive = !e.IsActive; await db.SaveChangesAsync(); TempData["Success"] = $"Metal '{e.MetalName}' {(e.IsActive ? "activated" : "deactivated")}."; }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleKaratAsync(int id)
    {
        var e = await db.MasterMetalKarats.FindAsync(id);
        if (e != null) { e.IsActive = !e.IsActive; await db.SaveChangesAsync(); TempData["Success"] = $"Karat '{e.KaratName}' {(e.IsActive ? "activated" : "deactivated")}."; }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleToneAsync(int id)
    {
        var e = await db.MasterMetalTones.FindAsync(id);
        if (e != null) { e.IsActive = !e.IsActive; await db.SaveChangesAsync(); TempData["Success"] = $"Tone '{e.ToneName}' {(e.IsActive ? "activated" : "deactivated")}."; }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleChartValueAsync(int id)
    {
        var e = await db.MasterMetalChartValues.FindAsync(id);
        if (e != null) { e.IsActive = !e.IsActive; await db.SaveChangesAsync(); TempData["Success"] = $"Chart value {(e.IsActive ? "activated" : "deactivated")}."; }
        return RedirectToPage();
    }
}
