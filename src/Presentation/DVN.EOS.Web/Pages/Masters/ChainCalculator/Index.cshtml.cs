using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.ChainCalculator;

[Authorize]
public class IndexModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<ChainCalcRate> Rates { get; private set; } = new();

    [BindProperty] public ChainFormInput Form { get; set; } = new();

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostSaveAsync()
    {
        var tenantId = currentUser.TenantId.Value;
        ChainCalcRate row;
        if (Form.Id > 0)
        {
            row = await db.ChainCalcRates.FirstOrDefaultAsync(r => r.Id == Form.Id && r.TenantId == tenantId)
                  ?? new ChainCalcRate { TenantId = tenantId };
        }
        else
        {
            row = new ChainCalcRate { TenantId = tenantId };
            db.ChainCalcRates.Add(row);
        }
        Apply(row);
        await db.SaveChangesAsync();
        TempData["Success"] = Form.Id > 0 ? "Chain rate updated." : "Chain rate added.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var tenantId = currentUser.TenantId.Value;
        var row = await db.ChainCalcRates.FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId);
        if (row is not null) db.ChainCalcRates.Remove(row);
        await db.SaveChangesAsync();
        TempData["Success"] = "Chain rate deleted.";
        return RedirectToPage();
    }

    private void Apply(ChainCalcRate r)
    {
        r.ChainType          = Form.ChainType;
        r.MaterialType       = Form.MaterialType;
        r.KaratLabel         = Form.KaratLabel;
        r.WidthMM            = Form.WidthMM;
        r.WeightPerCmGrams   = Form.WeightPerCmGrams;
        r.PricePerCmUSD      = Form.PricePerCmUSD;
        r.IsActive           = Form.IsActive;
        r.UpdatedAt          = DateTimeOffset.UtcNow;
    }

    private async Task LoadAsync()
    {
        var tenantId = currentUser.TenantId.Value;
        Rates = await db.ChainCalcRates
            .Where(r => r.TenantId == tenantId)
            .OrderBy(r => r.ChainType).ThenBy(r => r.MaterialType).ThenBy(r => r.KaratLabel)
            .ToListAsync();
    }
}

public class ChainFormInput
{
    public int     Id               { get; set; }
    public string  ChainType        { get; set; } = "";
    public string  MaterialType     { get; set; } = "GOLD_FILLED";
    public string  KaratLabel       { get; set; } = "GF10/14K";
    public decimal WidthMM          { get; set; }
    public decimal WeightPerCmGrams { get; set; }
    public decimal PricePerCmUSD    { get; set; }
    public bool    IsActive         { get; set; } = true;
}
