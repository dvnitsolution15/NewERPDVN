using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Masters.Vendors;

public class IndexModel(EosDbContext db) : PageModel
{
    public List<MasterStoneVendor> Vendors { get; set; } = new();

    public async Task OnGetAsync()
    {
        Vendors = await db.MasterStoneVendors.OrderBy(v => v.VendorId).ToListAsync();
    }

    public async Task<IActionResult> OnPostAddVendorAsync(string vendorName)
    {
        if (string.IsNullOrWhiteSpace(vendorName)) { TempData["Error"] = "Vendor name required."; return RedirectToPage(); }

        db.MasterStoneVendors.Add(new MasterStoneVendor { VendorName = vendorName.Trim(), IsActive = true });
        await db.SaveChangesAsync();
        TempData["Success"] = $"Vendor '{vendorName}' added.";
        return RedirectToPage();
    }
}
