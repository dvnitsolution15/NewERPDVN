using DVN.EOS.Inventory.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Services.Inventory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Inventory;

[Authorize]
public class StoneLedgerModel(
    EosDbContext db,
    IStoneLedgerService stoneLedger,
    ICurrentUserService currentUser) : PageModel
{
    public List<StoneBalance> Balances { get; private set; } = [];
    public List<EntryRow> RecentEntries { get; private set; } = [];
    public decimal TotalCaratsOnHand { get; private set; }
    public int TotalPiecesOnHand { get; private set; }

    public async Task OnGetAsync()
    {
        var tenantId = currentUser.TenantId;
        Balances = await stoneLedger.GetAllBalancesAsync(tenantId);

        TotalCaratsOnHand = Balances.Sum(b => b.TotalCarats);
        TotalPiecesOnHand = Balances.Sum(b => b.TotalPieces);

        var entries = await db.StoneLedger
            .Where(e => e.TenantId == tenantId)
            .OrderByDescending(e => e.EntryAt)
            .Take(200)
            .ToListAsync();

        RecentEntries = entries.Select(e => new EntryRow(
            e.EntryAt,
            e.MovementType.ToString(),
            IsInflow(e.MovementType),
            Math.Abs(e.Pieces),
            Math.Abs(e.Carats),
            e.LotId,
            e.ReferenceType,
            e.ReferenceId,
            e.Notes)).ToList();
    }

    private static bool IsInflow(StoneMovementType t) => t switch
    {
        StoneMovementType.Receipt or StoneMovementType.Return
            or StoneMovementType.Recovery or StoneMovementType.AdjustmentCredit
            or StoneMovementType.Opening => true,
        _ => false
    };

    public record EntryRow(
        DateTimeOffset EntryAt, string MovementType, bool IsInflow,
        int Pieces, decimal Carats, long? LotId,
        string ReferenceType, string ReferenceId, string? Notes);
}
