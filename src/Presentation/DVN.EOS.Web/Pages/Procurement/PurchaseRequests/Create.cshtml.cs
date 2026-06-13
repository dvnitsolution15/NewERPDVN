using DVN.EOS.Inventory.Domain;
using DVN.EOS.Procurement.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Procurement.PurchaseRequests;

[Authorize]
public class CreateModel(
    EosDbContext db,
    ICurrentUserService currentUser,
    ISequenceGenerator sequences,
    IAuditService audit) : PageModel
{
    public List<InventoryItem> Items { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Items = await db.InventoryItems
            .Where(i => i.TenantId == currentUser.TenantId && i.IsActive)
            .OrderBy(i => i.ItemCode)
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostAsync(
        string Department, string Priority, string? Notes,
        List<LineInput>? Lines)
    {
        if (string.IsNullOrWhiteSpace(Department))
        {
            TempData["Error"] = "Department is required.";
            await OnGetAsync();
            return Page();
        }

        var tenantId = currentUser.TenantId;
        var by = currentUser.UserId;

        if (!Enum.TryParse<PRPriority>(Priority, out var priority))
            priority = PRPriority.Normal;

        var prNumber = await sequences.NextAsync(tenantId, "PR");
        var pr = PurchaseRequest.Create(tenantId, prNumber, Department.Trim(), priority, by, Notes?.Trim());

        foreach (var l in Lines ?? [])
        {
            if (l.ItemId == Guid.Empty || string.IsNullOrWhiteSpace(l.Description)) continue;
            var line = PurchaseRequestLine.Create(
                pr.Id, l.ItemId, l.Description.Trim(),
                l.Qty, l.WeightGrams, l.WeightCarats, l.UOM ?? "pcs",
                l.RequiredByDate, null, null, null,
                l.EstUnitCost > 0 ? l.EstUnitCost : null,
                string.IsNullOrWhiteSpace(l.CostCurrency) ? null : l.CostCurrency);
            pr.AddLine(line);
        }

        db.PurchaseRequests.Add(pr);
        await db.SaveChangesAsync();

        await audit.LogAsync(new AuditEntry(
            tenantId, "PurchaseRequest", pr.Id.ToString(), "Created",
            by, HttpContext.Connection.RemoteIpAddress?.ToString(),
            null, new { pr.PRNumber, Department, Priority, LineCount = pr.Lines.Count }));

        TempData["Success"] = $"Purchase Request {prNumber} created.";
        return RedirectToPage("/Procurement/PurchaseRequests");
    }

    public record LineInput(
        Guid ItemId, string? Description, decimal Qty, decimal WeightGrams,
        decimal WeightCarats, string? UOM, DateOnly? RequiredByDate,
        decimal EstUnitCost = 0, string? CostCurrency = null);
}
