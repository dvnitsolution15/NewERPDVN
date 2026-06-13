using DVN.EOS.Procurement.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Procurement.GoodsReceipts;

[Authorize]
public class CreateModel(
    EosDbContext db,
    ICurrentUserService currentUser,
    ISequenceGenerator sequences,
    IAuditService audit) : PageModel
{
    public List<PurchaseOrder> OpenPOs { get; private set; } = [];
    public PurchaseOrder? SelectedPO { get; private set; }

    public async Task OnGetAsync(Guid? poId)
    {
        var tenantId = currentUser.TenantId;
        OpenPOs = await db.PurchaseOrders
            .Where(p => p.TenantId == tenantId
                && p.Status != POStatus.FullyReceived
                && p.Status != POStatus.Cancelled)
            .OrderByDescending(p => p.CreatedAt)
            .Take(100)
            .ToListAsync();

        if (poId.HasValue && poId.Value != Guid.Empty)
        {
            SelectedPO = await db.PurchaseOrders
                .Include(p => p.Lines)
                .FirstOrDefaultAsync(p => p.Id == poId.Value && p.TenantId == tenantId);
        }
    }

    public async Task<IActionResult> OnPostAsync(
        Guid POId, Guid VendorId, string GRNDate, string? Notes,
        List<LineInput>? Lines)
    {
        if (POId == Guid.Empty)
        {
            TempData["Error"] = "Please select a Purchase Order.";
            await OnGetAsync(null);
            return Page();
        }

        var tenantId = currentUser.TenantId;
        var by = currentUser.UserId;

        if (!DateOnly.TryParse(GRNDate, out var grnDate))
            grnDate = DateOnly.FromDateTime(DateTime.Today);

        var grnNumber = await sequences.NextAsync(tenantId, "GRN");
        var grn = GoodsReceiptNote.Create(tenantId, grnNumber, POId, VendorId, grnDate, by, Notes?.Trim());

        foreach (var l in Lines ?? [])
        {
            if (l.POLineId == Guid.Empty) continue;
            var line = GRNLine.Create(
                grn.Id, l.POLineId, l.ItemId,
                l.ReceivedQty, l.ReceivedWeightGrams, l.ReceivedWeightCarats,
                l.ActualUnitCost, l.CostUnit ?? "PerPiece", l.CostCurrency ?? "USD");
            grn.AddLine(line);
        }

        db.GoodsReceiptNotes.Add(grn);
        await db.SaveChangesAsync();

        await audit.LogAsync(new AuditEntry(
            tenantId, "GoodsReceiptNote", grn.Id.ToString(), "Created",
            by, HttpContext.Connection.RemoteIpAddress?.ToString(),
            null, new { grn.GRNNumber, POId, LineCount = grn.Lines.Count }));

        TempData["Success"] = $"GRN {grnNumber} created as Draft. Go to Goods Receipts list to post it.";
        return RedirectToPage("/Procurement/GoodsReceipts");
    }

    public record LineInput(
        Guid POLineId, Guid ItemId, decimal ReceivedQty, decimal ReceivedWeightGrams,
        decimal ReceivedWeightCarats, decimal ActualUnitCost,
        string? CostUnit = "PerPiece", string? CostCurrency = "USD");
}
