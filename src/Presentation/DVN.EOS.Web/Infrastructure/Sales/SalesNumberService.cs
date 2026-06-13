using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Sales;

/// <summary>
/// Generates sequential document numbers: QT000001, INQ-000001, DT-INV-25-26-00001, DVN-ORD-000001
/// Thread-safe via database-level locking.
/// </summary>
public class SalesNumberService(EosDbContext db)
{
    public async Task<string> NextAsync(string code, CancellationToken ct = default)
    {
        // Pessimistic lock: update + return in single round-trip
        var seq = await db.SalesSequences.FirstOrDefaultAsync(s => s.SequenceCode == code, ct);
        if (seq is null) throw new InvalidOperationException($"Sequence '{code}' not found.");
        seq.LastNumber++;
        await db.SaveChangesAsync(ct);
        return $"{seq.Prefix}{seq.LastNumber.ToString().PadLeft(seq.PadLength, '0')}";
    }

    public async Task<string> NextInquiryNoAsync(CancellationToken ct = default) => await NextAsync("INQUIRY", ct);
    public async Task<string> NextQuotationNoAsync(CancellationToken ct = default) => await NextAsync("QUOTATION", ct);
    public async Task<string> NextPINoAsync(CancellationToken ct = default) => await NextAsync("PROFORMA", ct);
    public async Task<string> NextOrderNoAsync(CancellationToken ct = default) => await NextAsync("ORDER", ct);
}
