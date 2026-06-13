using DVN.EOS.PLM.Domain;
using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.PriceCache;

[Authorize]
public class PriceCacheModel(EosDbContext db) : PageModel
{
    public List<MasterWebPriceMaster> Prices { get; private set; } = new();
    public Dictionary<Guid, string> SkuMap { get; private set; } = new();

    public async Task OnGetAsync() {
        Prices = await db.MasterWebPrices.Where(p=>p.IsActive).OrderByDescending(p=>p.CalculatedAt).Take(100).ToListAsync();
        var ids = Prices.Select(p=>p.DesignId).Distinct().ToList();
        SkuMap = await db.DesignMasters.Where(d=>ids.Contains(d.Id)).ToDictionaryAsync(d=>d.Id, d=>d.SKUNumber);
    }
}