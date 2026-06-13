using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace DVN.EOS.Web.Pages.Commercial.DVNProforma;
[Authorize]
public class DVNProformaModel(EosDbContext db) : PageModel
{
    public List<SalesProformaInvoice> PIs { get; private set; } = new();
    public async Task OnGetAsync() => PIs = await db.SalesProformaInvoices.Include(p => p.Lines).OrderByDescending(p => p.CreatedAt).Take(50).ToListAsync();
}