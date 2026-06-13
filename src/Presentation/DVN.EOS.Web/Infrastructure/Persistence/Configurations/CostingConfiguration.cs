using DVN.EOS.Costing.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVN.EOS.Web.Infrastructure.Persistence.Configurations;

public class CostingEntityConfiguration : IEntityTypeConfiguration<DVN.EOS.Costing.Domain.Costing>
{
    public void Configure(EntityTypeBuilder<DVN.EOS.Costing.Domain.Costing> b)
    {
        b.ToTable("Costings", "costing");
        b.HasKey(x => x.Id);
        b.Property(x => x.CostingNumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.RejectionReason).HasMaxLength(1000);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasMany(x => x.Versions).WithOne().HasForeignKey("CostingId").OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Scenarios).WithOne().HasForeignKey("CostingId").OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Versions).HasField("_versions").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(x => x.Scenarios).HasField("_scenarios").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.TenantId, x.CostingNumber }).IsUnique();
        b.HasIndex(x => x.RFQId);
        b.Ignore(x => x.DomainEvents);
        b.Ignore(x => x.ActiveVersion);
    }
}

public class CostingVersionConfiguration : IEntityTypeConfiguration<CostingVersion>
{
    public void Configure(EntityTypeBuilder<CostingVersion> b)
    {
        b.ToTable("CostingVersions", "costing");
        b.HasKey(x => x.Id);
        b.Property(x => x.SellingCurrency).HasMaxLength(3).IsRequired();
        b.Property(x => x.MarginStatus).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.MetalType).HasMaxLength(50);
        b.Property(x => x.MetalRateCurrency).HasMaxLength(3);
        b.Property(x => x.MetalRateSource).HasMaxLength(50);
        b.HasMany(x => x.Components).WithOne().HasForeignKey("VersionId").OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Components).HasField("_components").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.CostingId, x.VersionNumber }).IsUnique();
        b.Ignore(x => x.SellingPrice);
    }
}

public class CostComponentConfiguration : IEntityTypeConfiguration<CostComponent>
{
    public void Configure(EntityTypeBuilder<CostComponent> b)
    {
        b.ToTable("CostComponents", "costing");
        b.HasKey(x => x.Id);
        b.Property(x => x.ComponentType).HasConversion<string>().HasMaxLength(100);
        b.Property(x => x.Description).HasMaxLength(300);
        b.Property(x => x.UOM).HasMaxLength(20);
        b.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        b.Property(x => x.Notes).HasMaxLength(500);
    }
}

public class MetalRateSnapshotConfiguration : IEntityTypeConfiguration<MetalRateSnapshot>
{
    public void Configure(EntityTypeBuilder<MetalRateSnapshot> b)
    {
        b.ToTable("MetalRateSnapshots", "costing");
        b.HasKey(x => x.Id);
        b.Property(x => x.MetalType).HasMaxLength(50).IsRequired();
        b.Property(x => x.RateCurrency).HasMaxLength(3).IsRequired();
        b.Property(x => x.RateSource).HasMaxLength(50).HasDefaultValue("Live");
        b.Property(x => x.OverrideReason).HasMaxLength(500);
        b.HasIndex(x => new { x.TenantId, x.MetalType, x.Karat, x.SnapshotAt });
    }
}

public class MarginThresholdConfiguration : IEntityTypeConfiguration<MarginThreshold>
{
    public void Configure(EntityTypeBuilder<MarginThreshold> b)
    {
        b.ToTable("MarginThresholds", "costing");
        b.HasKey(x => x.Id);
        b.Property(x => x.ProductCategory).HasMaxLength(100);
        b.Property(x => x.CustomerTier).HasMaxLength(50);
    }
}

public class CostingScenarioConfiguration : IEntityTypeConfiguration<CostingScenario>
{
    public void Configure(EntityTypeBuilder<CostingScenario> b)
    {
        b.ToTable("CostingScenarios", "costing");
        b.HasKey(x => x.Id);
        b.Property(x => x.ScenarioName).HasMaxLength(200).IsRequired();
        b.Property(x => x.OverrideParametersJson).HasColumnType("nvarchar(max)");
        b.Property(x => x.ScenarioCurrency).HasMaxLength(3);
    }
}

public class PILineAnnexureConfiguration : IEntityTypeConfiguration<DVN.EOS.Costing.Domain.PILineAnnexure>
{
    public void Configure(EntityTypeBuilder<DVN.EOS.Costing.Domain.PILineAnnexure> b)
    {
        b.ToTable("PILineAnnexures", "costing");
        b.HasKey(x => x.Id);
        b.Property(x => x.ComponentType).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.Description).HasMaxLength(300).IsRequired();
        b.Property(x => x.GrossWeightGrams).HasPrecision(12, 4);
        b.Property(x => x.FinenessPpM).HasPrecision(6, 1);
        b.Property(x => x.PureWeightGrams).HasPrecision(12, 4);
        b.Property(x => x.WeightCarats).HasPrecision(10, 4);
        b.Property(x => x.UnitCost).HasPrecision(18, 4);
        b.Property(x => x.CostUnit).HasMaxLength(20).IsRequired();
        b.Property(x => x.CostCurrency).HasMaxLength(3).IsRequired();
        b.Property(x => x.TotalCostPerPc).HasPrecision(18, 4);
        b.Property(x => x.TotalCostForLine).HasPrecision(18, 4);
        b.HasIndex(x => new { x.PIId });
        b.HasIndex(x => new { x.PILineId });
    }
}
