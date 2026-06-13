using DVN.EOS.Inventory.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace DVN.EOS.Web.Pages.Inventory.Items;
[Authorize]
public class ItemDetailModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public InventoryItem? Item { get; private set; }
    public List<StockBalance> Balances { get; private set; } = new();
    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        Item = await db.InventoryItems.FirstOrDefaultAsync(i => i.Id == id && i.TenantId == currentUser.TenantId && !i.IsDeleted);
        if (Item is null) return NotFound();
        Balances = await db.StockBalances.Where(b => b.ItemId == id && b.TenantId == currentUser.TenantId).ToListAsync();
        return Page();
    }
    public async Task<IActionResult> OnPostEditAsync(Guid id, string itemName, decimal reorderPoint, decimal reorderQty) { var i = await db.InventoryItems.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId); if (i is null) return NotFound(); await db.SaveChangesAsync(); TempData["Success"] = "Item updated."; return RedirectToPage(new { id }); }
    public async Task<IActionResult> OnPostDeactivateAsync(Guid id) { var i = await db.InventoryItems.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId); if (i is null) return NotFound(); i.Deactivate(currentUser.UserId); await db.SaveChangesAsync(); TempData["Success"] = "Item deactivated."; return RedirectToPage(new { id }); }
}