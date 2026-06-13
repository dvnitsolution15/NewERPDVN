using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace DVN.EOS.Web.Pages.Commercial.DVNOrders;
[Authorize]
public class OrderDetailModel(EosDbContext db) : PageModel
{
    public DvnOrder? Order { get; private set; }
    public async Task OnGetAsync(int id) => Order = await db.DvnOrders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.DvnOrderId == id);
    public async Task<IActionResult> OnPostStatusAsync(int id, string status) {
        var o = await db.DvnOrders.FindAsync(id);
        if (o is null) return NotFound();
        o.Status = status;
        if (status == "Delivered") o.ActualDeliveryDate = DateOnly.FromDateTime(DateTime.Today);
        await db.SaveChangesAsync();
        TempData["Success"] = $"Order status updated to {status}.";
        return RedirectToPage(new { id });
    }
}