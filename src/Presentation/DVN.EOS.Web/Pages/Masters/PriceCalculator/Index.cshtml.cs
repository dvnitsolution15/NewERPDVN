using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.PriceCalculator;

[Authorize]
public class IndexModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    // ── Display data ───────────────────────────────────────────────────
    public PriceCalcConfig Config { get; private set; } = new();
    public List<PriceCalcMaterial> Materials { get; private set; } = new();
    public List<PriceCalcLaborRate> LaborRates { get; private set; } = new();

    // ── Settings form ──────────────────────────────────────────────────
    [BindProperty] public decimal GoldRate { get; set; }
    [BindProperty] public decimal SilverRate { get; set; }
    [BindProperty] public decimal UsdRate { get; set; }
    [BindProperty] public decimal AudRate { get; set; }
    [BindProperty] public decimal MetalLoss { get; set; }
    [BindProperty] public decimal LaborLoss { get; set; }

    // ── Inline save: material rates (FixedRate + ProductionLossPct) ────
    [BindProperty] public List<MaterialRateInput> MaterialRates { get; set; } = new();

    // ── Inline save: labor matrix ──────────────────────────────────────
    [BindProperty] public List<LaborRateInput> LaborMatrix { get; set; } = new();

    // ── Modal: add/edit material ───────────────────────────────────────
    [BindProperty] public MaterialFormInput MatForm { get; set; } = new();

    // ── Modal: add/edit labor rate ─────────────────────────────────────
    [BindProperty] public LaborFormInput LabForm { get; set; } = new();

    public async Task OnGetAsync() => await LoadDataAsync();

    // ── Save global settings ───────────────────────────────────────────
    public async Task<IActionResult> OnPostSaveSettingsAsync()
    {
        var tenantId = currentUser.TenantId.Value;
        var cfg = await db.PriceCalcConfigs.FirstOrDefaultAsync(c => c.TenantId == tenantId);
        if (cfg is null) { cfg = new PriceCalcConfig { TenantId = tenantId }; db.PriceCalcConfigs.Add(cfg); }
        cfg.GoldRate24KPerGram = GoldRate;
        cfg.SilverRatePerGram  = SilverRate;
        cfg.UsdRateINR  = UsdRate;
        cfg.AudRateINR  = AudRate;
        cfg.MetalLossPct = MetalLoss;
        cfg.LaborLossPct = LaborLoss;
        cfg.UpdatedAt   = DateTimeOffset.UtcNow;
        cfg.UpdatedBy   = currentUser.UserId.Value;
        await db.SaveChangesAsync();
        TempData["Success"] = "Settings saved.";
        return RedirectToPage();
    }

    // ── Save material rates inline (FixedRate + ProductionLossPct) ─────
    public async Task<IActionResult> OnPostSaveMaterialRatesAsync()
    {
        var tenantId = currentUser.TenantId.Value;
        foreach (var input in MaterialRates.Where(x => x.Id > 0))
        {
            var row = await db.PriceCalcMaterials
                .FirstOrDefaultAsync(m => m.Id == input.Id && m.TenantId == tenantId);
            if (row is null) continue;
            row.FixedRatePerGram  = input.FixedRatePerGram;
            row.ProductionLossPct = input.ProductionLossPct;
        }
        await db.SaveChangesAsync();
        TempData["Success"] = "Material rates saved.";
        return RedirectToPage();
    }

    // ── Save labor matrix inline ───────────────────────────────────────
    public async Task<IActionResult> OnPostSaveLaborMatrixAsync()
    {
        var tenantId = currentUser.TenantId.Value;
        foreach (var input in LaborMatrix.Where(x => x.Id > 0))
        {
            var row = await db.PriceCalcLaborRates
                .FirstOrDefaultAsync(r => r.Id == input.Id && r.TenantId == tenantId);
            if (row is null) continue;
            row.LaborQty3   = input.LaborQty3;
            row.LaborQty6   = input.LaborQty6;
            row.LaborQty15  = input.LaborQty15;
            row.LaborQty30  = input.LaborQty30;
            row.LaborQty60  = input.LaborQty60;
            row.LaborQty120 = input.LaborQty120;
            row.LaborQty240 = input.LaborQty240;
            row.UpdatedAt   = DateTimeOffset.UtcNow;
            row.UpdatedBy   = currentUser.UserId.Value;
        }
        await db.SaveChangesAsync();
        TempData["Success"] = "Labor rates saved.";
        return RedirectToPage();
    }

    // ── Add / Update material (modal) ──────────────────────────────────
    public async Task<IActionResult> OnPostSaveMaterialAsync()
    {
        var tenantId = currentUser.TenantId.Value;
        if (MatForm.Id > 0)
        {
            var row = await db.PriceCalcMaterials
                .FirstOrDefaultAsync(m => m.Id == MatForm.Id && m.TenantId == tenantId);
            if (row is null) return NotFound();
            ApplyMatForm(row);
        }
        else
        {
            var row = new PriceCalcMaterial { TenantId = tenantId, IsActive = true };
            ApplyMatForm(row);
            db.PriceCalcMaterials.Add(row);
        }
        await db.SaveChangesAsync();
        TempData["Success"] = MatForm.Id > 0 ? "Material updated." : "Material added.";
        return RedirectToPage();
    }

    // ── Delete material ────────────────────────────────────────────────
    public async Task<IActionResult> OnPostDeleteMaterialAsync(int id)
    {
        var tenantId = currentUser.TenantId.Value;
        var row = await db.PriceCalcMaterials
            .FirstOrDefaultAsync(m => m.Id == id && m.TenantId == tenantId);
        if (row is not null) db.PriceCalcMaterials.Remove(row);
        await db.SaveChangesAsync();
        TempData["Success"] = "Material deleted.";
        return RedirectToPage();
    }

    // ── Add / Update labor rate (modal) ────────────────────────────────
    public async Task<IActionResult> OnPostSaveLaborRateAsync()
    {
        var tenantId = currentUser.TenantId.Value;
        PriceCalcLaborRate? row;
        bool isNew = false;

        if (LabForm.Id > 0)
        {
            row = await db.PriceCalcLaborRates
                .FirstOrDefaultAsync(r => r.Id == LabForm.Id && r.TenantId == tenantId);
            if (row is null) return NotFound();
        }
        else
        {
            // Upsert: find by natural key so duplicate adds just update existing row
            row = await db.PriceCalcLaborRates
                .FirstOrDefaultAsync(r => r.TenantId == tenantId
                                       && r.MaterialType == LabForm.MaterialType
                                       && r.KaratLabel   == LabForm.KaratLabel);
            if (row is null)
            {
                row   = new PriceCalcLaborRate { TenantId = tenantId };
                isNew = true;
                db.PriceCalcLaborRates.Add(row);
            }
        }

        ApplyLabForm(row);
        await db.SaveChangesAsync();
        TempData["Success"] = isNew ? "Labor rate added." : "Labor rate updated.";
        return RedirectToPage();
    }

    // ── Delete labor rate ──────────────────────────────────────────────
    public async Task<IActionResult> OnPostDeleteLaborRateAsync(int id)
    {
        var tenantId = currentUser.TenantId.Value;
        var row = await db.PriceCalcLaborRates
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId);
        if (row is not null) db.PriceCalcLaborRates.Remove(row);
        await db.SaveChangesAsync();
        TempData["Success"] = "Labor rate deleted.";
        return RedirectToPage();
    }

    // ── Helpers ────────────────────────────────────────────────────────
    private void ApplyMatForm(PriceCalcMaterial row)
    {
        row.MaterialType      = MatForm.MaterialType;
        row.MaterialName      = MatForm.MaterialName;
        row.KaratLabel        = MatForm.KaratLabel;
        row.KaratFactor       = MatForm.KaratFactor;
        row.UseGoldRate       = MatForm.UseGoldRate;
        row.FixedRatePerGram  = MatForm.FixedRatePerGram;
        row.ProductionLossPct = MatForm.ProductionLossPct;
        row.SortOrder         = MatForm.SortOrder;
    }

    private void ApplyLabForm(PriceCalcLaborRate row)
    {
        row.MaterialType = LabForm.MaterialType;
        row.KaratLabel   = LabForm.KaratLabel;
        row.LaborQty3    = LabForm.LaborQty3;
        row.LaborQty6    = LabForm.LaborQty6;
        row.LaborQty15   = LabForm.LaborQty15;
        row.LaborQty30   = LabForm.LaborQty30;
        row.LaborQty60   = LabForm.LaborQty60;
        row.LaborQty120  = LabForm.LaborQty120;
        row.LaborQty240  = LabForm.LaborQty240;
        row.UpdatedAt    = DateTimeOffset.UtcNow;
        row.UpdatedBy    = currentUser.UserId.Value;
    }

    private async Task LoadDataAsync()
    {
        var tenantId = currentUser.TenantId.Value;
        Config = await db.PriceCalcConfigs.FirstOrDefaultAsync(c => c.TenantId == tenantId)
            ?? new PriceCalcConfig();
        Materials = await db.PriceCalcMaterials
            .Where(m => m.TenantId == tenantId && m.IsActive)
            .OrderBy(m => m.SortOrder)
            .ToListAsync();
        LaborRates = await db.PriceCalcLaborRates
            .Where(r => r.TenantId == tenantId)
            .ToListAsync();

        GoldRate   = Config.GoldRate24KPerGram;
        SilverRate = Config.SilverRatePerGram;
        UsdRate    = Config.UsdRateINR;
        AudRate    = Config.AudRateINR;
        MetalLoss  = Config.MetalLossPct;
        LaborLoss  = Config.LaborLossPct;
    }
}

// ── Input DTOs (not entities) ──────────────────────────────────────────
public class MaterialRateInput
{
    public int     Id                { get; set; }
    public string  MaterialType      { get; set; } = "";
    public string  KaratLabel        { get; set; } = "";
    public decimal FixedRatePerGram  { get; set; }
    public decimal ProductionLossPct { get; set; } = 3m;
}

public class LaborRateInput
{
    public int     Id          { get; set; }
    public string  MaterialType { get; set; } = "";
    public string  KaratLabel   { get; set; } = "";
    public decimal LaborQty3   { get; set; }
    public decimal LaborQty6   { get; set; }
    public decimal LaborQty15  { get; set; }
    public decimal LaborQty30  { get; set; }
    public decimal LaborQty60  { get; set; }
    public decimal LaborQty120 { get; set; }
    public decimal LaborQty240 { get; set; }
}

public class MaterialFormInput
{
    public int     Id                { get; set; }
    public string  MaterialType      { get; set; } = "GOLD";
    public string  MaterialName      { get; set; } = "";
    public string  KaratLabel        { get; set; } = "";
    public decimal KaratFactor       { get; set; } = 1m;
    public bool    UseGoldRate        { get; set; }
    public decimal FixedRatePerGram  { get; set; }
    public decimal ProductionLossPct { get; set; } = 3m;
    public int     SortOrder         { get; set; }
}

public class LaborFormInput
{
    public int     Id          { get; set; }
    public string  MaterialType { get; set; } = "GOLD";
    public string  KaratLabel   { get; set; } = "";
    public decimal LaborQty3   { get; set; }
    public decimal LaborQty6   { get; set; }
    public decimal LaborQty15  { get; set; }
    public decimal LaborQty30  { get; set; }
    public decimal LaborQty60  { get; set; }
    public decimal LaborQty120 { get; set; }
    public decimal LaborQty240 { get; set; }
}
