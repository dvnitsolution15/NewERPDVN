using DVN.EOS.SharedKernel.Primitives;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DVN.EOS.Web.Infrastructure.Persistence;

public class TenantIdConverter() : ValueConverter<TenantId, Guid>(
    tenantId => tenantId.Value,
    guid => new TenantId(guid));

public class UserIdConverter() : ValueConverter<UserId, Guid>(
    userId => userId.Value,
    guid => new UserId(guid));
