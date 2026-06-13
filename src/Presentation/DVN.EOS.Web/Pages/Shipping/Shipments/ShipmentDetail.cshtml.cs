using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Shipping.Domain;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace DVN.EOS.Web.Pages.Shipping.Shipments;
[Authorize]
public class ShipmentDetailModel(EosDbContext db, ICurrentUserService currentUser) : PageModel
{
    public Shipment? Shipment { get; private set; }
    public async Task<IActionResult> OnGetAsync(Guid id) { Shipment = await db.Shipments.FirstOrDefaultAsync(s => s.Id == id && s.TenantId == currentUser.TenantId && !s.IsDeleted); return Shipment is null ? NotFound() : Page(); }
    public async Task<IActionResult> OnPostBookAsync(Guid id, string carrier, string tracking) { var s = await db.Shipments.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId); if (s is null) return NotFound(); s.Book(carrier, "Standard", tracking, currentUser.UserId); await db.SaveChangesAsync(); TempData["Success"] = "Shipment booked."; return RedirectToPage(new { id }); }
    public async Task<IActionResult> OnPostDeliverAsync(Guid id) { var s = await db.Shipments.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId); if (s is null) return NotFound(); s.MarkDelivered(null, currentUser.UserId); await db.SaveChangesAsync(); TempData["Success"] = "Shipment marked as delivered."; return RedirectToPage(new { id }); }
    public async Task<IActionResult> OnPostFinalizeLandedCostAsync(Guid id, decimal freight, decimal insurance, decimal duty, decimal brokerage, decimal other) { var s = await db.Shipments.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId); if (s is null) return NotFound(); s.FinalizeLandedCost(freight, insurance, duty, brokerage, other, currentUser.UserId); await db.SaveChangesAsync(); TempData["Success"] = "Landed cost finalized."; return RedirectToPage(new { id }); }
}