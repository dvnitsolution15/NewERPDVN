using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.FindingsCalculator;

[Authorize]
public class IndexModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public List<FindingsCalcRate> Rates { get; private set; } = new();

    [BindProperty] public FindingsFormInput Form { get; set; } = new();

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostSaveAsync()
    {
        var tenantId = currentUser.TenantId.Value;
        FindingsCalcRate row;
        if (Form.Id > 0)
        {
            row = await db.FindingsCalcRates.FirstOrDefaultAsync(r => r.Id == Form.Id && r.TenantId == tenantId)
                  ?? new FindingsCalcRate { TenantId = tenantId };
        }
        else
        {
            row = new FindingsCalcRate { TenantId = tenantId };
            db.FindingsCalcRates.Add(row);
        }
        Apply(row);
        await db.SaveChangesAsync();
        TempData["Success"] = Form.Id > 0 ? "Findings rate updated." : "Findings rate added.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var tenantId = currentUser.TenantId.Value;
        var row = await db.FindingsCalcRates.FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId);
        if (row is not null) db.FindingsCalcRates.Remove(row);
        await db.SaveChangesAsync();
        TempData["Success"] = "Findings rate deleted.";
        return RedirectToPage();
    }

    private void Apply(FindingsCalcRate r)
    {
        r.FindingsType       = Form.FindingsType;
        r.MaterialType       = Form.MaterialType;
        r.KaratLabel         = Form.KaratLabel;
        r.PricePerPieceUSD   = Form.PricePerPieceUSD;
        r.IsActive           = Form.IsActive;
        r.UpdatedAt          = DateTimeOffset.UtcNow;
    }

    private async Task LoadAsync()
    {
        var tenantId = currentUser.TenantId.Value;
        Rates = await db.FindingsCalcRates
            .Where(r => r.TenantId == tenantId)
            .OrderBy(r => r.FindingsType).ThenBy(r => r.MaterialType)
            .ToListAsync();
    }
}

public class FindingsFormInput
{
    public int     Id               { get; set; }
    public string  FindingsType     { get; set; } = "";
    public string? MaterialType     { get; set; }
    public string? KaratLabel       { get; set; }
    public decimal PricePerPieceUSD { get; set; }
    public bool    IsActive         { get; set; } = true;
}
