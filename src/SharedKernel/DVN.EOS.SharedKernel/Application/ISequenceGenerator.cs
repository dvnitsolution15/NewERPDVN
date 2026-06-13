using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.SharedKernel.Application;

public interface ISequenceGenerator
{
    Task<string> NextAsync(TenantId tenantId, string sequenceCode, CancellationToken ct = default);
}
