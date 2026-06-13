using DVN.EOS.MetalAccounting.Application;
using DVN.EOS.MetalAccounting.Application.DTOs;
using DVN.EOS.MetalAccounting.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.SharedKernel.ValueObjects;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Repositories;

public class MetalLedgerRepository(EosDbContext db) : IMetalLedgerRepository
{
    public async Task<MetalLedger?> GetByIdAsync(Guid id, TenantId tenantId, CancellationToken ct = default) =>
        await db.MetalLedgers.FirstOrDefaultAsync(l => l.Id == id && l.TenantId == tenantId, ct);

    public async Task<MetalLedger?> GetByMetalIdentityAsync(MetalIdentity identity, TenantId tenantId, CancellationToken ct = default) =>
        await db.MetalLedgers.FirstOrDefaultAsync(l =>
            l.TenantId == tenantId &&
            EF.Property<string>(l, "MetalType") == identity.MetalType.ToString() &&
            EF.Property<decimal>(l, "Karat") == identity.Karat, ct);

    public async Task<MetalLedger> GetOrCreateAsync(MetalIdentity identity, TenantId tenantId, UserId createdBy, CancellationToken ct = default)
    {
        var ledger = await GetByMetalIdentityAsync(identity, tenantId, ct);
        if (ledger is not null) return ledger;

        ledger = MetalLedger.Create(tenantId, identity, createdBy);
        db.MetalLedgers.Add(ledger);
        await db.SaveChangesAsync(ct);
        return ledger;
    }

    public async Task<List<MetalBalanceDto>> GetAllBalancesAsync(TenantId tenantId, CancellationToken ct = default)
    {
        // Calculate balances from the entries table directly
        var balances = await db.MetalLedgerEntries
            .Where(e => e.TenantId == tenantId)
            .GroupBy(e => new { e.MetalType, e.Karat })
            .Select(g => new
            {
                g.Key.MetalType,
                g.Key.Karat,
                Balance = g.Sum(e =>
                    (e.MovementType == MetalMovementType.Receipt || e.MovementType == MetalMovementType.Return ||
                     e.MovementType == MetalMovementType.Recovery || e.MovementType == MetalMovementType.AdjustmentCredit ||
                     e.MovementType == MetalMovementType.TransferIn)
                    ? e.PureWeightGrams
                    : -e.PureWeightGrams),
                Count = g.Count(),
                LastEntry = g.Max(e => e.EntryAt)
            }).ToListAsync(ct);

        return balances.Select(b => new MetalBalanceDto(
            b.MetalType.ToString(),
            b.Karat,
            KaratLabel(b.MetalType, b.Karat),
            Math.Round(b.Balance, 4),
            b.Count,
            b.LastEntry)).ToList();
    }

    public async Task<PagedResult<MetalLedgerEntryDto>> GetEntriesAsync(
        TenantId tenantId, string? metalType, decimal? karat,
        string? movementType, DateTimeOffset? fromDate, DateTimeOffset? toDate,
        int page, int pageSize, CancellationToken ct = default)
    {
        var q = db.MetalLedgerEntries.Where(e => e.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(metalType) && Enum.TryParse<MetalType>(metalType, true, out var mt))
            q = q.Where(e => e.MetalType == mt);
        if (karat.HasValue) q = q.Where(e => e.Karat == karat.Value);
        if (fromDate.HasValue) q = q.Where(e => e.EntryAt >= fromDate.Value);
        if (toDate.HasValue) q = q.Where(e => e.EntryAt <= toDate.Value);

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(e => e.EntryAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(e => new MetalLedgerEntryDto(
                e.Id, e.MetalType.ToString(), e.Karat, e.MovementType.ToString(),
                e.GrossWeightGrams, e.PureWeightGrams, e.SignedPureWeight,
                e.ReferenceType, e.ReferenceId, e.Notes, e.EntryAt))
            .ToListAsync(ct);

        return new PagedResult<MetalLedgerEntryDto>(items, page, pageSize, total);
    }

    public async Task<MetalAuditReportDto> GetAuditReportAsync(
        TenantId tenantId, string metalType, decimal karat,
        DateTimeOffset fromDate, DateTimeOffset toDate, CancellationToken ct = default)
    {
        if (!Enum.TryParse<MetalType>(metalType, true, out var mt))
            return new MetalAuditReportDto(metalType, karat, fromDate, toDate, 0, 0, 0, 0, 0, 0, 0, 0, true);

        var entries = await db.MetalLedgerEntries
            .Where(e => e.TenantId == tenantId && e.MetalType == mt && e.Karat == karat)
            .ToListAsync(ct);

        decimal opening = entries.Where(e => e.EntryAt < fromDate).Sum(e => e.SignedPureWeight);
        var period = entries.Where(e => e.EntryAt >= fromDate && e.EntryAt <= toDate).ToList();

        decimal receipts = period.Where(e => e.MovementType == MetalMovementType.Receipt).Sum(e => e.PureWeightGrams);
        decimal issues = period.Where(e => e.MovementType == MetalMovementType.Issue).Sum(e => e.PureWeightGrams);
        decimal returns = period.Where(e => e.MovementType == MetalMovementType.Return).Sum(e => e.PureWeightGrams);
        decimal recovery = period.Where(e => e.MovementType == MetalMovementType.Recovery).Sum(e => e.PureWeightGrams);
        decimal loss = period.Where(e => e.MovementType == MetalMovementType.Loss).Sum(e => e.PureWeightGrams);
        decimal adjCredit = period.Where(e => e.MovementType == MetalMovementType.AdjustmentCredit).Sum(e => e.PureWeightGrams);
        decimal adjDebit = period.Where(e => e.MovementType == MetalMovementType.AdjustmentDebit).Sum(e => e.PureWeightGrams);
        decimal adjustments = adjCredit - adjDebit;

        decimal closing = Math.Round(opening + receipts - issues + returns + recovery - loss + adjustments, 4);
        decimal expectedClosing = entries.Where(e => e.EntryAt <= toDate).Sum(e => e.SignedPureWeight);
        bool isBalanced = Math.Abs(closing - Math.Round(expectedClosing, 4)) < 0.001m;

        return new MetalAuditReportDto(metalType, karat, fromDate, toDate,
            Math.Round(opening, 4), receipts, issues, returns, recovery, loss, adjustments, closing, isBalanced);
    }

    public async Task SaveAsync(MetalLedger aggregate, CancellationToken ct = default)
    {
        // For append-only: save only the newly added entries, not the aggregate itself
        // The MetalLedger aggregate is tracked but entries are added via db.MetalLedgerEntries
        foreach (var entry in db.ChangeTracker.Entries<MetalLedgerEntry>()
            .Where(e => e.State == Microsoft.EntityFrameworkCore.EntityState.Added))
        {
            // already tracked — just save
        }

        var ledgerEntry = db.Entry(aggregate);
        if (ledgerEntry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            db.MetalLedgers.Add(aggregate);

        await db.SaveChangesAsync(ct);
        aggregate.ClearDomainEvents();
    }

    private static string KaratLabel(MetalType type, decimal karat) => type switch
    {
        MetalType.Gold => karat switch
        {
            999.9m or 999m => "24K Gold",
            958m => "23K Gold",
            916m => "22K Gold",
            750m => "18K Gold",
            585m => "14K Gold",
            375m => "9K Gold",
            _ => $"{karat}‰ Gold"
        },
        MetalType.Silver => $"{karat}‰ Silver",
        MetalType.Platinum => $"{karat}‰ Platinum",
        _ => $"{type} {karat}‰"
    };
}

public class MetalFixingRepository(EosDbContext db) : IMetalFixingRepository
{
    public async Task<MetalFixing?> GetByIdAsync(Guid id, TenantId tenantId, CancellationToken ct = default) =>
        await db.MetalFixings.FirstOrDefaultAsync(f => f.Id == id && f.TenantId == tenantId, ct);

    public async Task<List<MetalFixingDto>> GetUnfixedAsync(TenantId tenantId, CancellationToken ct = default) =>
        await db.MetalFixings
            .Where(f => f.TenantId == tenantId && f.Status == MetalFixingStatus.Unfixed)
            .Select(f => new MetalFixingDto(f.Id, f.OrderId,
                EF.Property<string>(f, "MetalType"), EF.Property<decimal>(f, "Karat"),
                f.WeightCommittedGrams, f.Status.ToString(), f.FixingDate,
                f.FixingRatePerGram, f.FixedMetalCost, f.CreatedAt))
            .ToListAsync(ct);

    public async Task<List<MetalFixingDto>> GetByOrderAsync(Guid orderId, TenantId tenantId, CancellationToken ct = default) =>
        await db.MetalFixings
            .Where(f => f.TenantId == tenantId && f.OrderId == orderId)
            .Select(f => new MetalFixingDto(f.Id, f.OrderId,
                EF.Property<string>(f, "MetalType"), EF.Property<decimal>(f, "Karat"),
                f.WeightCommittedGrams, f.Status.ToString(), f.FixingDate,
                f.FixingRatePerGram, f.FixedMetalCost, f.CreatedAt))
            .ToListAsync(ct);

    public async Task SaveAsync(MetalFixing aggregate, CancellationToken ct = default)
    {
        var entry = db.Entry(aggregate);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            db.MetalFixings.Add(aggregate);
        await db.SaveChangesAsync(ct);
        aggregate.ClearDomainEvents();
    }
}
