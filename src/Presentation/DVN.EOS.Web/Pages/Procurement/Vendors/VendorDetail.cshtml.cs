using DVN.EOS.Procurement.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace DVN.EOS.Web.Pages.Procurement.Vendors;
[Authorize]
public class VendorDetailModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public Vendor? Vendor { get; private set; }
    public async Task<IActionResult> OnGetAsync(Guid id) { Vendor = await db.Vendors.FirstOrDefaultAsync(v => v.Id == id && v.TenantId == currentUser.TenantId && !v.IsDeleted); return Vendor is null ? NotFound() : Page(); }
    public async Task<IActionResult> OnPostEditAsync(Guid id, string legalName, string? country, string? paymentTerms) { var v = await db.Vendors.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId); if (v is null) return NotFound(); await db.SaveChangesAsync(); TempData["Success"] = "Vendor updated."; return RedirectToPage(new { id }); }
    public async Task<IActionResult> OnPostActivateAsync(Guid id) { var v = await db.Vendors.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId); if (v is null) return NotFound(); v.Activate(currentUser.UserId); await db.SaveChangesAsync(); TempData["Success"] = "Vendor activated."; return RedirectToPage(new { id }); }
    public async Task<IActionResult> OnPostBlacklistAsync(Guid id) { var v = await db.Vendors.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId); if (v is null) return NotFound(); try { v.Blacklist(currentUser.UserId); await db.SaveChangesAsync(); TempData["Success"] = "Vendor blacklisted."; } catch (Exception ex) { TempData["Error"] = ex.Message; } return RedirectToPage(new { id }); }
}