using DVN.EOS.MetalAccounting.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVN.EOS.Web.Infrastructure.Persistence.Configurations;

public class MetalLedgerConfiguration : IEntityTypeConfiguration<MetalLedger>
{
    public void Configure(EntityTypeBuilder<MetalLedger> b)
    {
        b.ToTable("MetalLedgers", "metal");
        b.HasKey(x => x.Id);
        b.OwnsOne(x => x.MetalIdentity, mi =>
        {
            mi.Property(m => m.MetalType).HasColumnName("MetalType").HasConversion<string>().HasMaxLength(50);
            mi.Property(m => m.Karat).HasColumnName("Karat").HasPrecision(8, 3);
            mi.Ignore(m => m.PurityFactor);
            mi.Ignore(m => m.KaratLabel);
        });
        b.HasIndex(x => x.TenantId);
        b.Ignore(x => x.DomainEvents);
        // Entries are stored in MetalLedgerEntries table — queried via TenantId + MetalType + Karat
        // They are not loaded through a nav property to preserve append-only semantics
        b.Ignore(x => x.Entries);
        b.Ignore(x => x.ClosingPureWeightGrams);
        b.Ignore(x => x.EntryCount);
    }
}

public class MetalLedgerEntryConfiguration : IEntityTypeConfiguration<MetalLedgerEntry>
{
    public void Configure(EntityTypeBuilder<MetalLedgerEntry> b)
    {
        b.ToTable("MetalLedgerEntries", "metal");
        b.HasKey(x => x.Id);
        b.Property(x => x.MetalType).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.MovementType).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.GrossWeightGrams).HasPrecision(12, 4);
        b.Property(x => x.PureWeightGrams).HasPrecision(12, 4);
        b.Property(x => x.PurityFactor).HasPrecision(8, 6);
        b.Property(x => x.Karat).HasPrecision(8, 3);
        b.Property(x => x.ReferenceType).HasMaxLength(100).IsRequired();
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.Property(x => x.PieceCount);
        b.Property(x => x.LotId);
        b.HasIndex(x => new { x.TenantId, x.MetalType, x.Karat, x.EntryAt });
        b.HasIndex(x => new { x.TenantId, x.ReferenceType, x.ReferenceId });
        b.Ignore(x => x.SignedPureWeight);
    }
}

public class MetalFixingConfiguration : IEntityTypeConfiguration<MetalFixing>
{
    public void Configure(EntityTypeBuilder<MetalFixing> b)
    {
        b.ToTable("MetalFixings", "metal");
        b.HasKey(x => x.Id);
        b.OwnsOne(x => x.MetalIdentity, mi =>
        {
            mi.Property(m => m.MetalType).HasColumnName("MetalType").HasConversion<string>().HasMaxLength(50);
            mi.Property(m => m.Karat).HasColumnName("Karat").HasPrecision(8, 3);
            mi.Ignore(m => m.PurityFactor);
            mi.Ignore(m => m.KaratLabel);
        });
        b.Property(x => x.WeightCommittedGrams).HasPrecision(12, 4);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.FixingCurrency).HasMaxLength(3);
        b.HasIndex(x => new { x.TenantId, x.Status });
        b.Ignore(x => x.DomainEvents);
    }
}
