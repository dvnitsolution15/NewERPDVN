using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.StoneCalculator;

[Authorize]
public class IndexModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<StoneCalcRate> Rates { get; private set; } = new();

    [BindProperty] public StoneFormInput Form { get; set; } = new();

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostSaveAsync()
    {
        var tenantId = currentUser.TenantId.Value;
        StoneCalcRate row;
        if (Form.Id > 0)
        {
            row = await db.StoneCalcRates.FirstOrDefaultAsync(r => r.Id == Form.Id && r.TenantId == tenantId)
                  ?? new StoneCalcRate { TenantId = tenantId };
        }
        else
        {
            row = new StoneCalcRate { TenantId = tenantId };
            db.StoneCalcRates.Add(row);
        }
        Apply(row);
        await db.SaveChangesAsync();
        TempData["Success"] = Form.Id > 0 ? "Stone rate updated." : "Stone rate added.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var tenantId = currentUser.TenantId.Value;
        var row = await db.StoneCalcRates.FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId);
        if (row is not null) db.StoneCalcRates.Remove(row);
        await db.SaveChangesAsync();
        TempData["Success"] = "Stone rate deleted.";
        return RedirectToPage();
    }

    private void Apply(StoneCalcRate r)
    {
        r.StoneName          = Form.StoneName;
        r.StoneShape         = Form.StoneShape;
        r.StoneSizeMM        = Form.StoneSizeMM;
        r.StoneColor         = Form.StoneColor;
        r.Clarity            = Form.Clarity;
        r.WeightPerPieceCt   = Form.WeightPerPieceCt;
        r.PricePerCaratUSD   = Form.PricePerCaratUSD;
        r.PricePerPieceUSD   = Form.PricePerPieceUSD;
        r.PricingBasis       = Form.PricingBasis;
        r.IsActive           = Form.IsActive;
        r.EffectiveDate      = Form.EffectiveDate == default ? DateOnly.FromDateTime(DateTime.Today) : Form.EffectiveDate;
        r.UpdatedAt          = DateTimeOffset.UtcNow;
    }

    private async Task LoadAsync()
    {
        var tenantId = currentUser.TenantId.Value;
        Rates = await db.StoneCalcRates
            .Where(r => r.TenantId == tenantId)
            .OrderBy(r => r.StoneName).ThenBy(r => r.StoneShape).ThenBy(r => r.StoneSizeMM)
            .ToListAsync();
    }
}

public class StoneFormInput
{
    public int     Id               { get; set; }
    public string  StoneName        { get; set; } = "";
    public string? StoneShape       { get; set; }
    public string? StoneSizeMM      { get; set; }
    public string? StoneColor       { get; set; }
    public string? Clarity          { get; set; }
    public decimal WeightPerPieceCt { get; set; }
    public decimal PricePerCaratUSD { get; set; }
    public decimal PricePerPieceUSD { get; set; }
    public string  PricingBasis     { get; set; } = "PerCarat";
    public bool    IsActive         { get; set; } = true;
    public DateOnly EffectiveDate   { get; set; }
}
