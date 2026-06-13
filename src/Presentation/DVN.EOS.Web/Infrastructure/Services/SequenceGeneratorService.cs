using DVN.EOS.Platform.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Services;

public class SequenceGeneratorService(EosDbContext db) : ISequenceGenerator
{
    public async Task<string> NextAsync(TenantId tenantId, string sequenceCode, CancellationToken ct = default)
    {
        // Retry loop for optimistic concurrency
        for (int attempt = 0; attempt < 5; attempt++)
        {
            var sequence = await db.DocumentSequences
                .Where(s => s.TenantId == tenantId && s.SequenceCode == sequenceCode)
                .FirstOrDefaultAsync(ct)
                ?? throw new InvalidOperationException(
                    $"Sequence '{sequenceCode}' not configured for tenant '{tenantId.Value}'.");

            var number = sequence.GetNext();

            try
            {
                await db.SaveChangesAsync(ct);
                return number;
            }
            catch (DbUpdateConcurrencyException)
            {
                db.Entry(sequence).Reload();
                if (attempt == 4) throw;
            }
        }

        throw new InvalidOperationException("Failed to generate sequence number after 5 attempts.");
    }
}
