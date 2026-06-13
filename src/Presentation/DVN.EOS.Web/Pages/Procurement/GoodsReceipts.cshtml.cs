using DVN.EOS.Procurement.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Services.Inventory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Procurement;

[Authorize]
public class GoodsReceiptsModel(
    EosDbContext db,
    IInventoryReceiptService receiptService,
    IAuditService audit,
    ICurrentUserService currentUser) : PageModel
{
    public List<GRNRow> GRNs { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var tenantId = currentUser.TenantId;

        var grns = await db.GoodsReceiptNotes
            .Include(g => g.Lines)
            .Where(g => g.TenantId == tenantId)
            .OrderByDescending(g => g.CreatedAt)
            .Take(200)
            .ToListAsync();

        GRNs = grns.Select(g => new GRNRow(
            g.Id,
            g.GRNNumber,
            g.VendorId,
            g.POId,
            g.Lines.Count,
            g.InspectionResult.ToString(),
            g.Status.ToString(),
            g.GRNDate)).ToList();
    }

    public async Task<IActionResult> OnPostPostAsync(Guid grnId)
    {
        var tenantId = currentUser.TenantId;
        var result = await receiptService.PostGRNAsync(grnId, tenantId, currentUser.UserId);

        if (result.Success)
        {
            TempData["Success"] = $"GRN posted successfully. {result.CreatedLotIds.Count} lot(s) created.";
            await audit.LogAsync(new AuditEntry(
                tenantId, "GoodsReceiptNote", grnId.ToString(), "Posted",
                currentUser.UserId, HttpContext.Connection.RemoteIpAddress?.ToString(),
                null, new { LotIds = result.CreatedLotIds }));
        }
        else
            TempData["Error"] = $"Post failed: {result.Error}";

        return RedirectToPage();
    }

    public record GRNRow(
        Guid Id, string GRNNumber,
        Guid VendorId, Guid POId,
        int LineCount, string Inspection, string Status,
        DateOnly ReceivedDate);
}
