using DVN.EOS.Platform.Domain;
using DVN.EOS.SharedKernel.Primitives;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVN.EOS.Web.Infrastructure.Persistence.Configurations;

public class TenantEntityConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("Tenants", "platform");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TenantCode).HasMaxLength(50).IsRequired();
        builder.Property(t => t.LegalName).HasMaxLength(300).IsRequired();
        builder.Property(t => t.TradeName).HasMaxLength(300);
        builder.Property(t => t.BaseCurrencyCode).HasMaxLength(3).IsRequired().HasDefaultValue("USD");
        builder.Property(t => t.BaseTimezone).HasMaxLength(100).IsRequired().HasDefaultValue("UTC");
        builder.Property(t => t.DefaultLanguage).HasMaxLength(10).IsRequired().HasDefaultValue("en-US");
        builder.Property(t => t.LogoBlobUri).HasMaxLength(1000);
        builder.Property(t => t.AddressLine1).HasMaxLength(300);
        builder.Property(t => t.City).HasMaxLength(100);
        builder.Property(t => t.Country).HasMaxLength(100);
        builder.Property(t => t.Phone).HasMaxLength(50);
        builder.Property(t => t.Email).HasMaxLength(256);
        builder.Property(t => t.TaxId).HasMaxLength(100);
        builder.Property(t => t.GSTNumber).HasMaxLength(50);
        builder.Property(t => t.LicensePlan).HasMaxLength(50).IsRequired().HasDefaultValue("ENTERPRISE");

        builder.Property(t => t.TenantId).IsRequired();
        builder.Property(t => t.CreatedBy).IsRequired();
        builder.Property(t => t.UpdatedBy).IsRequired();
        builder.Property(t => t.IsDeleted).HasDefaultValue(false);

        builder.HasIndex(t => t.TenantCode).IsUnique();

        builder.Ignore(t => t.DomainEvents);
    }
}

public class TenantConfigurationEntityConfiguration : IEntityTypeConfiguration<DVN.EOS.Platform.Domain.TenantConfiguration>
{
    public void Configure(EntityTypeBuilder<DVN.EOS.Platform.Domain.TenantConfiguration> builder)
    {
        builder.ToTable("TenantConfigurations", "platform");
        builder.HasKey(tc => tc.Id);

        builder.Property(tc => tc.ConfigKey).HasMaxLength(200).IsRequired();
        builder.Property(tc => tc.ConfigValue);
        builder.Property(tc => tc.DataType).HasMaxLength(50).IsRequired().HasDefaultValue("String");
        builder.Property(tc => tc.Module).HasMaxLength(100);
        builder.Property(tc => tc.Description).HasMaxLength(500);

        builder.HasIndex(tc => new { tc.TenantId, tc.ConfigKey }).IsUnique();
    }
}

public class DocumentSequenceConfiguration : IEntityTypeConfiguration<DocumentSequence>
{
    public void Configure(EntityTypeBuilder<DocumentSequence> builder)
    {
        builder.ToTable("DocumentSequences", "platform");
        builder.HasKey(ds => ds.Id);

        builder.Property(ds => ds.SequenceCode).HasMaxLength(50).IsRequired();
        builder.Property(ds => ds.Prefix).HasMaxLength(20);
        builder.Property(ds => ds.Suffix).HasMaxLength(20);
        builder.Property(ds => ds.CurrentValue).IsRequired().HasDefaultValue(0);
        builder.Property(ds => ds.Padding).IsRequired().HasDefaultValue(5);

        builder.HasIndex(ds => new { ds.TenantId, ds.SequenceCode }).IsUnique();
    }
}

public class CurrencyConfiguration : IEntityTypeConfiguration<Currency>
{
    public void Configure(EntityTypeBuilder<Currency> builder)
    {
        builder.ToTable("Currencies", "platform");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(c => c.CurrencyName).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Symbol).HasMaxLength(10);
        builder.Property(c => c.DecimalPlaces).IsRequired().HasDefaultValue(2);

        builder.HasIndex(c => c.CurrencyCode).IsUnique();
    }
}

public class ExchangeRateConfiguration : IEntityTypeConfiguration<ExchangeRate>
{
    public void Configure(EntityTypeBuilder<ExchangeRate> builder)
    {
        builder.ToTable("ExchangeRates", "platform");
        builder.HasKey(er => er.Id);

        builder.Property(er => er.FromCurrency).HasMaxLength(3).IsRequired();
        builder.Property(er => er.ToCurrency).HasMaxLength(3).IsRequired();
        builder.Property(er => er.Rate).HasPrecision(18, 6).IsRequired();
        builder.Property(er => er.Source).HasMaxLength(50).IsRequired().HasDefaultValue("Manual");

        builder.HasIndex(er => new { er.TenantId, er.FromCurrency, er.ToCurrency, er.RateDate });
    }
}

public class SystemAuditEntryConfiguration : IEntityTypeConfiguration<SystemAuditEntry>
{
    public void Configure(EntityTypeBuilder<SystemAuditEntry> builder)
    {
        builder.ToTable("SystemAuditLog", "platform");
        builder.HasKey(a => a.LogId);

        builder.Property(a => a.EntityType).HasMaxLength(100).IsRequired();
        builder.Property(a => a.EntityId).HasMaxLength(100).IsRequired();
        builder.Property(a => a.Action).HasMaxLength(50).IsRequired();
        builder.Property(a => a.ChangedByName).HasMaxLength(200);
        builder.Property(a => a.IpAddress).HasMaxLength(45);
        builder.Property(a => a.OldValues).HasColumnType("nvarchar(max)");
        builder.Property(a => a.NewValues).HasColumnType("nvarchar(max)");

        builder.HasIndex(a => new { a.TenantId, a.EntityType, a.EntityId, a.ChangedAt });
        builder.HasIndex(a => new { a.TenantId, a.ChangedBy, a.ChangedAt });
    }
}
