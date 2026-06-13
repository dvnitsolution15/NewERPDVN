using DVN.EOS.Web.Infrastructure.Masters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVN.EOS.Web.Infrastructure.Persistence.Configurations;

public class MasterCategoryConfiguration : IEntityTypeConfiguration<MasterCategory>
{
    public void Configure(EntityTypeBuilder<MasterCategory> b)
    {
        b.ToTable("Categories", "masters");
        b.HasKey(x => x.CategoryId);
        b.Property(x => x.CategoryId).ValueGeneratedOnAdd();
        b.Property(x => x.CategoryName).HasMaxLength(100).IsRequired();
        b.Property(x => x.DisplayOrder).HasDefaultValue(0);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasIndex(x => x.CategoryName).IsUnique();
    }
}

public class MasterSubcategoryConfiguration : IEntityTypeConfiguration<MasterSubcategory>
{
    public void Configure(EntityTypeBuilder<MasterSubcategory> b)
    {
        b.ToTable("Subcategories", "masters");
        b.HasKey(x => x.SubcategoryId);
        b.Property(x => x.SubcategoryId).ValueGeneratedOnAdd();
        b.Property(x => x.SubcategoryName).HasMaxLength(150).IsRequired();
        b.Property(x => x.DisplayOrder).HasDefaultValue(0);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasOne(x => x.Category)
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CategoryId, x.SubcategoryName }).IsUnique();
    }
}

public class MasterMetalConfiguration : IEntityTypeConfiguration<MasterMetal>
{
    public void Configure(EntityTypeBuilder<MasterMetal> b)
    {
        b.ToTable("Metals", "masters");
        b.HasKey(x => x.MetalId);
        b.Property(x => x.MetalId).ValueGeneratedOnAdd();
        b.Property(x => x.MetalName).HasMaxLength(50).IsRequired();
        b.Property(x => x.MetalCode).HasMaxLength(10);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasIndex(x => x.MetalCode).IsUnique().HasFilter("[MetalCode] IS NOT NULL");
    }
}

public class MasterMetalKaratConfiguration : IEntityTypeConfiguration<MasterMetalKarat>
{
    public void Configure(EntityTypeBuilder<MasterMetalKarat> b)
    {
        b.ToTable("MetalKarats", "masters");
        b.HasKey(x => x.KaratId);
        b.Property(x => x.KaratId).ValueGeneratedOnAdd();
        b.Property(x => x.KaratName).HasMaxLength(20).IsRequired();
        b.Property(x => x.KaratValue).HasPrecision(8, 4).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasOne(x => x.Metal)
            .WithMany()
            .HasForeignKey(x => x.MetalId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class MasterMetalToneConfiguration : IEntityTypeConfiguration<MasterMetalTone>
{
    public void Configure(EntityTypeBuilder<MasterMetalTone> b)
    {
        b.ToTable("MetalTones", "masters");
        b.HasKey(x => x.ToneId);
        b.Property(x => x.ToneId).ValueGeneratedOnAdd();
        b.Property(x => x.ToneName).HasMaxLength(50).IsRequired();
        b.Property(x => x.ColorHex).HasMaxLength(7);
        b.Property(x => x.IsActive).HasDefaultValue(true);
    }
}

public class MasterMetalChartValueConfiguration : IEntityTypeConfiguration<MasterMetalChartValue>
{
    public void Configure(EntityTypeBuilder<MasterMetalChartValue> b)
    {
        b.ToTable("MetalChartValues", "masters");
        b.HasKey(x => x.ChartValueId);
        b.Property(x => x.ChartValueId).ValueGeneratedOnAdd();
        b.Property(x => x.ChartValue).HasPrecision(10, 6).IsRequired();
        b.Property(x => x.Description).HasMaxLength(200);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasOne(x => x.Metal)
            .WithMany()
            .HasForeignKey(x => x.MetalId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Karat)
            .WithMany()
            .HasForeignKey(x => x.KaratId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.MetalId, x.KaratId }).IsUnique();
    }
}

public class MasterDailyMetalRateConfiguration : IEntityTypeConfiguration<MasterDailyMetalRate>
{
    public void Configure(EntityTypeBuilder<MasterDailyMetalRate> b)
    {
        b.ToTable("DailyMetalRates", "masters");
        b.HasKey(x => x.RateId);
        b.Property(x => x.RateId).ValueGeneratedOnAdd();
        b.Property(x => x.KitcoRateUSD).HasPrecision(18, 4).IsRequired();
        b.Property(x => x.OunceRate).HasPrecision(18, 6).HasDefaultValue(31.1035m);
        b.Property(x => x.DollarRate).HasPrecision(18, 4).IsRequired();
        b.Property(x => x.RatePerGramINR).HasPrecision(18, 4);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasOne(x => x.Metal)
            .WithMany()
            .HasForeignKey(x => x.MetalId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Karat)
            .WithMany()
            .HasForeignKey(x => x.KaratId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.MetalId, x.KaratId, x.RateDate });
    }
}

public class MasterMetalTaxChargeConfiguration : IEntityTypeConfiguration<MasterMetalTaxCharge>
{
    public void Configure(EntityTypeBuilder<MasterMetalTaxCharge> b)
    {
        b.ToTable("MetalTaxCharges", "masters");
        b.HasKey(x => x.TaxId);
        b.Property(x => x.TaxId).ValueGeneratedOnAdd();
        b.Property(x => x.DomainId).HasDefaultValue(1);
        b.Property(x => x.ImportDutyPct).HasPrecision(8, 4).HasDefaultValue(0m);
        b.Property(x => x.OctroiPct).HasPrecision(8, 4).HasDefaultValue(0m);
        b.Property(x => x.VATPct).HasPrecision(8, 4).HasDefaultValue(0m);
        b.Property(x => x.ExcisePct).HasPrecision(8, 4).HasDefaultValue(0m);
        b.Property(x => x.GSTPct).HasPrecision(8, 4).HasDefaultValue(3.0m);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasOne(x => x.Metal)
            .WithMany()
            .HasForeignKey(x => x.MetalId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class MasterStoneConfiguration : IEntityTypeConfiguration<MasterStone>
{
    public void Configure(EntityTypeBuilder<MasterStone> b)
    {
        b.ToTable("Stones", "masters");
        b.HasKey(x => x.StoneId);
        b.Property(x => x.StoneId).ValueGeneratedOnAdd();
        b.Property(x => x.StoneName).HasMaxLength(100).IsRequired();
        b.Property(x => x.StoneCode).HasMaxLength(20);
        b.Property(x => x.IsDefault).HasDefaultValue(false);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasIndex(x => x.StoneCode).IsUnique().HasFilter("[StoneCode] IS NOT NULL");
    }
}

public class MasterStoneShapeConfiguration : IEntityTypeConfiguration<MasterStoneShape>
{
    public void Configure(EntityTypeBuilder<MasterStoneShape> b)
    {
        b.ToTable("StoneShapes", "masters");
        b.HasKey(x => x.ShapeId);
        b.Property(x => x.ShapeId).ValueGeneratedOnAdd();
        b.Property(x => x.ShapeName).HasMaxLength(50).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true);
    }
}

public class MasterStoneSizeConfiguration : IEntityTypeConfiguration<MasterStoneSize>
{
    public void Configure(EntityTypeBuilder<MasterStoneSize> b)
    {
        b.ToTable("StoneSizes", "masters");
        b.HasKey(x => x.SizeId);
        b.Property(x => x.SizeId).ValueGeneratedOnAdd();
        b.Property(x => x.SizeName).HasMaxLength(50).IsRequired();
        b.Property(x => x.SizeMM).HasPrecision(8, 2);
        b.Property(x => x.IsActive).HasDefaultValue(true);
    }
}

public class MasterStoneColorConfiguration : IEntityTypeConfiguration<MasterStoneColor>
{
    public void Configure(EntityTypeBuilder<MasterStoneColor> b)
    {
        b.ToTable("StoneColors", "masters");
        b.HasKey(x => x.ColorId);
        b.Property(x => x.ColorId).ValueGeneratedOnAdd();
        b.Property(x => x.ColorName).HasMaxLength(50).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true);
    }
}

public class MasterStoneClarityConfiguration : IEntityTypeConfiguration<MasterStoneClarity>
{
    public void Configure(EntityTypeBuilder<MasterStoneClarity> b)
    {
        b.ToTable("StoneClarity", "masters");
        b.HasKey(x => x.ClarityId);
        b.Property(x => x.ClarityId).ValueGeneratedOnAdd();
        b.Property(x => x.ClarityName).HasMaxLength(50).IsRequired();
        b.Property(x => x.IsDefault).HasDefaultValue(false);
        b.Property(x => x.IsActive).HasDefaultValue(true);
    }
}

public class MasterStonePriceMasterConfiguration : IEntityTypeConfiguration<MasterStonePriceMaster>
{
    public void Configure(EntityTypeBuilder<MasterStonePriceMaster> b)
    {
        b.ToTable("StonePriceMaster", "masters");
        b.HasKey(x => x.PriceId);
        b.Property(x => x.PriceId).ValueGeneratedOnAdd();
        b.Property(x => x.Price).HasPrecision(18, 4).IsRequired();
        b.Property(x => x.PriceCurrency).HasMaxLength(3).HasDefaultValue("INR");
        b.Property(x => x.VendorId).HasDefaultValue(1);
        b.Property(x => x.DomainId).HasDefaultValue(1);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasOne(x => x.Stone).WithMany().HasForeignKey(x => x.StoneId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Shape).WithMany().HasForeignKey(x => x.ShapeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Size).WithMany().HasForeignKey(x => x.SizeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Color).WithMany().HasForeignKey(x => x.ColorId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Clarity).WithMany().HasForeignKey(x => x.ClarityId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.StoneId, x.ShapeId, x.SizeId, x.ColorId, x.ClarityId, x.VendorId, x.DomainId })
            .IsUnique()
            .HasFilter("[IsActive]=1");
    }
}

public class MasterGradeConfiguration : IEntityTypeConfiguration<MasterGrade>
{
    public void Configure(EntityTypeBuilder<MasterGrade> b)
    {
        b.ToTable("Grades", "masters");
        b.HasKey(x => x.GradeId);
        b.Property(x => x.GradeId).ValueGeneratedOnAdd();
        b.Property(x => x.GradeCode).HasMaxLength(1).IsRequired();
        b.Property(x => x.GradeName).HasMaxLength(50).IsRequired();
        b.Property(x => x.Description).HasMaxLength(200);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasIndex(x => x.GradeCode).IsUnique();
    }
}

public class MasterWebsiteDomainConfiguration : IEntityTypeConfiguration<MasterWebsiteDomain>
{
    public void Configure(EntityTypeBuilder<MasterWebsiteDomain> b)
    {
        b.ToTable("WebsiteDomains", "masters");
        b.HasKey(x => x.DomainId);
        b.Property(x => x.DomainId).ValueGeneratedOnAdd();
        b.Property(x => x.DomainName).HasMaxLength(100).IsRequired();
        b.Property(x => x.DomainUrl).HasMaxLength(200);
        b.Property(x => x.BuyingUnit).HasMaxLength(10).HasDefaultValue("Pcs");
        b.Property(x => x.IsActive).HasDefaultValue(true);
    }
}

public class MasterStoneVendorConfiguration : IEntityTypeConfiguration<MasterStoneVendor>
{
    public void Configure(EntityTypeBuilder<MasterStoneVendor> b)
    {
        b.ToTable("StoneVendors", "masters");
        b.HasKey(x => x.VendorId);
        b.Property(x => x.VendorId).ValueGeneratedOnAdd();
        b.Property(x => x.VendorName).HasMaxLength(100).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true);
    }
}

// ─── Phase 3 Pricing Engine Configurations ────────────────────────────────

public class MasterProductionProcessConfiguration : IEntityTypeConfiguration<MasterProductionProcess>
{
    public void Configure(EntityTypeBuilder<MasterProductionProcess> b)
    {
        b.ToTable("ProductionProcesses", "masters");
        b.HasKey(x => x.ProcessId);
        b.Property(x => x.ProcessId).ValueGeneratedOnAdd();
        b.Property(x => x.ProcessName).HasMaxLength(100).IsRequired();
        b.Property(x => x.ProcessCode).HasMaxLength(20).IsRequired();
        b.Property(x => x.IsDefault).HasDefaultValue(false);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasIndex(x => x.ProcessCode).IsUnique();
    }
}

public class MasterProductionCombinationConfiguration : IEntityTypeConfiguration<MasterProductionCombination>
{
    public void Configure(EntityTypeBuilder<MasterProductionCombination> b)
    {
        b.ToTable("ProductionCombinations", "masters");
        b.HasKey(x => x.CombinationId);
        b.Property(x => x.CombinationId).ValueGeneratedOnAdd();
        b.Property(x => x.CombinationName).HasMaxLength(100).IsRequired();
        b.Property(x => x.IsDefault).HasDefaultValue(false);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasOne(x => x.Process)
            .WithMany()
            .HasForeignKey(x => x.ProcessId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class MasterLabourTypeConfiguration : IEntityTypeConfiguration<MasterLabourType>
{
    public void Configure(EntityTypeBuilder<MasterLabourType> b)
    {
        b.ToTable("LabourTypes", "masters");
        b.HasKey(x => x.LabourTypeId);
        b.Property(x => x.LabourTypeId).ValueGeneratedOnAdd();
        b.Property(x => x.LabourBasis).HasMaxLength(10).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasOne(x => x.Category)
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.CategoryId).IsUnique();
    }
}

public class MasterLabourRateConfiguration : IEntityTypeConfiguration<MasterLabourRate>
{
    public void Configure(EntityTypeBuilder<MasterLabourRate> b)
    {
        b.ToTable("LabourRates", "masters");
        b.HasKey(x => x.RateId);
        b.Property(x => x.RateId).ValueGeneratedOnAdd();
        b.Property(x => x.ProcessId).HasDefaultValue(13);
        b.Property(x => x.CombinationId).HasDefaultValue(19);
        b.Property(x => x.DomainId).HasDefaultValue(1);
        b.Property(x => x.LabourBasis).HasMaxLength(10).IsRequired();
        b.Property(x => x.PerGramRate).HasPrecision(18, 4).HasDefaultValue(0m);
        b.Property(x => x.PerPieceRate).HasPrecision(18, 4).HasDefaultValue(0m);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
        b.HasIndex(x => new { x.CategoryId, x.MetalId, x.KaratId, x.GradeId, x.DomainId, x.ProcessId })
            .HasFilter("[IsActive]=1");
    }
}

public class MasterSettingChargeConfiguration : IEntityTypeConfiguration<MasterSettingCharge>
{
    public void Configure(EntityTypeBuilder<MasterSettingCharge> b)
    {
        b.ToTable("SettingCharges", "masters");
        b.HasKey(x => x.ChargeId);
        b.Property(x => x.ChargeId).ValueGeneratedOnAdd();
        b.Property(x => x.DomainId).HasDefaultValue(1);
        b.Property(x => x.ProcessId).HasDefaultValue(13);
        b.Property(x => x.SizeFromMM).HasPrecision(8, 2);
        b.Property(x => x.SizeToMM).HasPrecision(8, 2);
        b.Property(x => x.ChargePerStoneINR).HasPrecision(18, 4);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
    }
}

public class MasterPlatingRateConfiguration : IEntityTypeConfiguration<MasterPlatingRate>
{
    public void Configure(EntityTypeBuilder<MasterPlatingRate> b)
    {
        b.ToTable("PlatingRates", "masters");
        b.HasKey(x => x.PlatingRateId);
        b.Property(x => x.PlatingRateId).ValueGeneratedOnAdd();
        b.Property(x => x.WidthFromMM).HasPrecision(8, 2).HasDefaultValue(0m);
        b.Property(x => x.WidthToMM).HasPrecision(8, 2).HasDefaultValue(999m);
        b.Property(x => x.OverlayPatternId).HasDefaultValue(2);
        b.Property(x => x.SubPatternId).HasDefaultValue(3);
        b.Property(x => x.DomainId).HasDefaultValue(1);
        b.Property(x => x.PricePerPieceINR).HasPrecision(18, 4).HasDefaultValue(0m);
        b.Property(x => x.PricePerGramINR).HasPrecision(18, 4).HasDefaultValue(0m);
        b.Property(x => x.IsActive).HasDefaultValue(true);
    }
}

public class MasterPackingRateConfiguration : IEntityTypeConfiguration<MasterPackingRate>
{
    public void Configure(EntityTypeBuilder<MasterPackingRate> b)
    {
        b.ToTable("PackingRates", "masters");
        b.HasKey(x => x.PackingRateId);
        b.Property(x => x.PackingRateId).ValueGeneratedOnAdd();
        b.Property(x => x.DomainId).HasDefaultValue(1);
        b.Property(x => x.PricePerPieceINR).HasPrecision(18, 4);
        b.Property(x => x.IsActive).HasDefaultValue(true);
    }
}

public class MasterMarginRateConfiguration : IEntityTypeConfiguration<MasterMarginRate>
{
    public void Configure(EntityTypeBuilder<MasterMarginRate> b)
    {
        b.ToTable("MarginRates", "masters");
        b.HasKey(x => x.MarginId);
        b.Property(x => x.MarginId).ValueGeneratedOnAdd();
        b.Property(x => x.DomainId).HasDefaultValue(1);
        b.Property(x => x.MarginBasis).HasMaxLength(10).HasDefaultValue("Percent");
        b.Property(x => x.MarginValue).HasPrecision(8, 4);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasIndex(x => new { x.DomainId, x.GradeId }).HasFilter("[IsActive]=1");
    }
}

public class MasterWebPriceMasterConfiguration : IEntityTypeConfiguration<MasterWebPriceMaster>
{
    public void Configure(EntityTypeBuilder<MasterWebPriceMaster> b)
    {
        b.ToTable("WebPriceMaster", "masters");
        b.HasKey(x => x.WebPriceId);
        b.Property(x => x.WebPriceId).ValueGeneratedOnAdd();
        b.Property(x => x.DesignId).IsRequired();
        b.Property(x => x.MetalWeightGrams).HasPrecision(18, 6);
        b.Property(x => x.MetalPriceINR).HasPrecision(18, 4);
        b.Property(x => x.StonePriceINR).HasPrecision(18, 4);
        b.Property(x => x.SettingChargesINR).HasPrecision(18, 4);
        b.Property(x => x.LabourPriceINR).HasPrecision(18, 4);
        b.Property(x => x.PlatingPriceINR).HasPrecision(18, 4);
        b.Property(x => x.PackingPriceINR).HasPrecision(18, 4);
        b.Property(x => x.TotalCostINR).HasPrecision(18, 4);
        b.Property(x => x.MarginPct).HasPrecision(8, 4);
        b.Property(x => x.MarginAmtINR).HasPrecision(18, 4);
        b.Property(x => x.FinalPriceINR).HasPrecision(18, 4);
        b.Property(x => x.FinalPriceUSD).HasPrecision(18, 4);
        b.Property(x => x.DollarRateUsed).HasPrecision(18, 4);
        b.Property(x => x.KitcoRateUsed).HasPrecision(18, 4);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.CalculatedAt).HasDefaultValueSql("GETUTCDATE()");
        b.HasIndex(x => new { x.DesignId, x.DomainId, x.GradeId, x.MetalId, x.KaratId })
            .IsUnique()
            .HasFilter("[IsActive]=1");
        b.HasMany(x => x.StoneDetails)
            .WithOne(x => x.WebPrice)
            .HasForeignKey(x => x.WebPriceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class MasterWebPriceStoneDetailConfiguration : IEntityTypeConfiguration<MasterWebPriceStoneDetail>
{
    public void Configure(EntityTypeBuilder<MasterWebPriceStoneDetail> b)
    {
        b.ToTable("WebPriceStoneDetails", "masters");
        b.HasKey(x => x.DetailId);
        b.Property(x => x.DetailId).ValueGeneratedOnAdd();
        b.Property(x => x.Quantity).HasPrecision(18, 4);
        b.Property(x => x.PricePerPieceINR).HasPrecision(18, 4);
        b.Property(x => x.TotalPriceINR).HasPrecision(18, 4);
        b.Property(x => x.SettingChargeINR).HasPrecision(18, 4);
    }
}

public class PriceCalcConfigConfiguration : IEntityTypeConfiguration<PriceCalcConfig>
{
    public void Configure(EntityTypeBuilder<PriceCalcConfig> b)
    {
        b.ToTable("PriceCalcConfig", "masters");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.GoldRate24KPerGram).HasPrecision(10, 2).HasDefaultValue(9000m);
        b.Property(x => x.SilverRatePerGram).HasPrecision(10, 2).HasDefaultValue(90m);
        b.Property(x => x.UsdRateINR).HasPrecision(10, 4).HasDefaultValue(84m);
        b.Property(x => x.AudRateINR).HasPrecision(10, 4).HasDefaultValue(55m);
        b.Property(x => x.MetalLossPct).HasPrecision(5, 2).HasDefaultValue(3m);
        b.Property(x => x.LaborLossPct).HasPrecision(5, 2).HasDefaultValue(35m);
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
        b.HasIndex(x => x.TenantId).IsUnique();
    }
}

public class PriceCalcMaterialConfiguration : IEntityTypeConfiguration<PriceCalcMaterial>
{
    public void Configure(EntityTypeBuilder<PriceCalcMaterial> b)
    {
        b.ToTable("PriceCalcMaterials", "masters");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.MaterialType).HasMaxLength(20).IsRequired();
        b.Property(x => x.MaterialName).HasMaxLength(100).IsRequired();
        b.Property(x => x.KaratLabel).HasMaxLength(20).IsRequired();
        b.Property(x => x.KaratFactor).HasPrecision(8, 6).HasDefaultValue(1m);
        b.Property(x => x.UseGoldRate).HasDefaultValue(false);
        b.Property(x => x.FixedRatePerGram).HasPrecision(10, 2).HasDefaultValue(0m);
        b.Property(x => x.ProductionLossPct).HasPrecision(5, 2).HasDefaultValue(3m);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasIndex(x => new { x.TenantId, x.MaterialType, x.KaratLabel }).IsUnique();
    }
}

public class PriceCalcLaborRateConfiguration : IEntityTypeConfiguration<PriceCalcLaborRate>
{
    public void Configure(EntityTypeBuilder<PriceCalcLaborRate> b)
    {
        b.ToTable("PriceCalcLaborRates", "masters");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.MaterialType).HasMaxLength(20).IsRequired();
        b.Property(x => x.KaratLabel).HasMaxLength(20).IsRequired();
        b.Property(x => x.LaborQty3).HasPrecision(10, 2);
        b.Property(x => x.LaborQty6).HasPrecision(10, 2);
        b.Property(x => x.LaborQty15).HasPrecision(10, 2);
        b.Property(x => x.LaborQty30).HasPrecision(10, 2);
        b.Property(x => x.LaborQty60).HasPrecision(10, 2);
        b.Property(x => x.LaborQty120).HasPrecision(10, 2);
        b.Property(x => x.LaborQty240).HasPrecision(10, 2);
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
        b.HasIndex(x => new { x.TenantId, x.MaterialType, x.KaratLabel }).IsUnique();
    }
}

public class StoneCalcRateConfiguration : IEntityTypeConfiguration<StoneCalcRate>
{
    public void Configure(EntityTypeBuilder<StoneCalcRate> b)
    {
        b.ToTable("StoneCalcRates", "masters");
        b.HasKey(x => x.Id);
        b.Property(x => x.StoneName).HasMaxLength(100).IsRequired();
        b.Property(x => x.StoneShape).HasMaxLength(100);
        b.Property(x => x.StoneSizeMM).HasMaxLength(30);
        b.Property(x => x.StoneColor).HasMaxLength(50);
        b.Property(x => x.Clarity).HasMaxLength(30);
        b.Property(x => x.WeightPerPieceCt).HasPrecision(12, 6).HasDefaultValue(0m);
        b.Property(x => x.PricePerCaratUSD).HasPrecision(18, 4).HasDefaultValue(0m);
        b.Property(x => x.PricePerPieceUSD).HasPrecision(18, 4).HasDefaultValue(0m);
        b.Property(x => x.PricingBasis).HasMaxLength(20).HasDefaultValue("PerCarat");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
        b.HasIndex(x => x.TenantId);
    }
}

public class ChainCalcRateConfiguration : IEntityTypeConfiguration<ChainCalcRate>
{
    public void Configure(EntityTypeBuilder<ChainCalcRate> b)
    {
        b.ToTable("ChainCalcRates", "masters");
        b.HasKey(x => x.Id);
        b.Property(x => x.ChainType).HasMaxLength(100).IsRequired();
        b.Property(x => x.MaterialType).HasMaxLength(30).IsRequired();
        b.Property(x => x.KaratLabel).HasMaxLength(30).IsRequired();
        b.Property(x => x.WidthMM).HasPrecision(8, 2).HasDefaultValue(0m);
        b.Property(x => x.WeightPerCmGrams).HasPrecision(12, 6).HasDefaultValue(0m);
        b.Property(x => x.PricePerCmUSD).HasPrecision(18, 4).HasDefaultValue(0m);
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
        b.HasIndex(x => x.TenantId);
    }
}

public class FindingsCalcRateConfiguration : IEntityTypeConfiguration<FindingsCalcRate>
{
    public void Configure(EntityTypeBuilder<FindingsCalcRate> b)
    {
        b.ToTable("FindingsCalcRates", "masters");
        b.HasKey(x => x.Id);
        b.Property(x => x.FindingsType).HasMaxLength(100).IsRequired();
        b.Property(x => x.MaterialType).HasMaxLength(30);
        b.Property(x => x.KaratLabel).HasMaxLength(30);
        b.Property(x => x.PricePerPieceUSD).HasPrecision(18, 4).HasDefaultValue(0m);
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
        b.HasIndex(x => x.TenantId);
    }
}
