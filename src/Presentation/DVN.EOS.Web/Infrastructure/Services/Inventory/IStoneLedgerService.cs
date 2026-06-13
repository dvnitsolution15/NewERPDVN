using DVN.EOS.Inventory.Domain;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Services.Inventory;

public record StoneBalance(
    int StoneId, int ShapeId, int SizeId, int ColorId, int ClarityId,
    int TotalPieces, decimal TotalCarats, decimal TotalGrams);

public interface IStoneLedgerService
{
    Task PostAsync(StoneLedgerEntry entry, CancellationToken ct = default);
    Task<StoneBalance?> GetBalanceAsync(TenantId tenantId,
        int stoneId, int shapeId, int sizeId, int colorId, int clarityId,
        CancellationToken ct = default);
    Task<List<StoneBalance>> GetAllBalancesAsync(TenantId tenantId, CancellationToken ct = default);
}

public class StoneLedgerService(EosDbContext db) : IStoneLedgerService
{
    public async Task PostAsync(StoneLedgerEntry entry, CancellationToken ct = default)
    {
        db.StoneLedger.Add(entry);
        await db.SaveChangesAsync(ct);
    }

    public async Task<StoneBalance?> GetBalanceAsync(TenantId tenantId,
        int stoneId, int shapeId, int sizeId, int colorId, int clarityId,
        CancellationToken ct = default)
    {
        var entries = await db.StoneLedger
            .Where(e => e.TenantId == tenantId &&
                        e.StoneId == stoneId && e.ShapeId == shapeId &&
                        e.SizeId == sizeId && e.ColorId == colorId && e.ClarityId == clarityId)
            .ToListAsync(ct);

        if (!entries.Any()) return null;

        return new StoneBalance(
            stoneId, shapeId, sizeId, colorId, clarityId,
            entries.Sum(e => e.SignedPieces),
            entries.Sum(e => e.SignedCarats),
            entries.Sum(e => e.SignedCarats) * 0.2m);
    }

    public async Task<List<StoneBalance>> GetAllBalancesAsync(TenantId tenantId, CancellationToken ct = default)
    {
        var entries = await db.StoneLedger
            .Where(e => e.TenantId == tenantId)
            .ToListAsync(ct);

        return entries
            .GroupBy(e => (e.StoneId, e.ShapeId, e.SizeId, e.ColorId, e.ClarityId))
            .Select(g => new StoneBalance(
                g.Key.StoneId, g.Key.ShapeId, g.Key.SizeId, g.Key.ColorId, g.Key.ClarityId,
                g.Sum(e => e.SignedPieces),
                g.Sum(e => e.SignedCarats),
                g.Sum(e => e.SignedCarats) * 0.2m))
            .Where(b => b.TotalCarats != 0 || b.TotalPieces != 0)
            .ToList();
    }
}
