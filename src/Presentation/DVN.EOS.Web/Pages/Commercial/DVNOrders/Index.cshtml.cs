using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace DVN.EOS.Web.Pages.Commercial.DVNOrders;
[Authorize]
public class DVNOrdersModel(EosDbContext db) : PageModel
{
    public List<DvnOrder> Orders { get; private set; } = new();
    public async Task OnGetAsync() => Orders = await db.DvnOrders.Include(o => o.Lines).OrderByDescending(o => o.CreatedAt).Take(50).ToListAsync();
}