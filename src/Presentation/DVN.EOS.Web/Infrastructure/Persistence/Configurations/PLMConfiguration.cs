using DVN.EOS.PLM.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVN.EOS.Web.Infrastructure.Persistence.Configurations;

public class DesignMasterConfiguration : IEntityTypeConfiguration<DesignMaster>
{
    public void Configure(EntityTypeBuilder<DesignMaster> b)
    {
        b.ToTable("Designs", "design");
        b.HasKey(x => x.Id);

        b.Property(x => x.SKUNumber).HasMaxLength(20).IsRequired();
        b.Property(x => x.Status).IsRequired();
        b.Property(x => x.CategoryId).IsRequired();
        b.Property(x => x.CategoryName).HasMaxLength(100).IsRequired();
        b.Property(x => x.SubcategoryId).IsRequired();
        b.Property(x => x.SubcategoryName).HasMaxLength(150).IsRequired();
        b.Property(x => x.WaxWeight).HasPrecision(18, 4).IsRequired();
        b.Property(x => x.IsExclusiveClient).HasDefaultValue(false);
        b.Property(x => x.ExclusiveClientName).HasMaxLength(200);
        b.Property(x => x.MasterDyeNumber).HasMaxLength(100);
        b.Property(x => x.MainTextureId);
        b.Property(x => x.MainTextureName).HasMaxLength(100);
        b.Property(x => x.SubTextureId);
        b.Property(x => x.SubTextureName).HasMaxLength(100);
        b.Property(x => x.Title).HasMaxLength(300);
        b.Property(x => x.Description).HasColumnType("nvarchar(max)");
        b.Property(x => x.Tags).HasMaxLength(500);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);

        // Unique SKU per tenant (active records only)
        b.HasIndex(x => new { x.TenantId, x.SKUNumber }).IsUnique().HasFilter("[IsDeleted]=0");
        b.HasIndex(x => new { x.TenantId, x.Status, x.IsDeleted });
        b.HasIndex(x => new { x.TenantId, x.CategoryId, x.IsDeleted });

        // Navigations — back-field access so EF doesn't need setters
        b.HasMany(x => x.References)
            .WithOne()
            .HasForeignKey("DesignId")
            .OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.References)
            .HasField("_references")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasMany(x => x.Stones)
            .WithOne()
            .HasForeignKey("DesignId")
            .OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Stones)
            .HasField("_stones")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasMany(x => x.Metals)
            .WithOne()
            .HasForeignKey("DesignId")
            .OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Metals)
            .HasField("_metals")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasMany(x => x.Findings)
            .WithOne()
            .HasForeignKey("DesignId")
            .OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Findings)
            .HasField("_findings")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasMany(x => x.Images)
            .WithOne()
            .HasForeignKey("DesignId")
            .OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Images)
            .HasField("_images")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasMany(x => x.Dimensions)
            .WithOne()
            .HasForeignKey("DesignId")
            .OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Dimensions)
            .HasField("_dimensions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        b.Ignore(x => x.DomainEvents);
        b.Ignore(x => x.IsActiveForQuotation);
    }
}

public class DesignReferenceConfiguration : IEntityTypeConfiguration<DesignReference>
{
    public void Configure(EntityTypeBuilder<DesignReference> b)
    {
        b.ToTable("DesignReferences", "design");
        b.HasKey(x => x.Id);
        b.Property(x => x.DesignId).IsRequired();
        b.Property(x => x.ReferenceType).HasConversion<string>().HasMaxLength(50).IsRequired();
        b.Property(x => x.ReferenceValue).HasMaxLength(100).IsRequired();
        b.HasIndex(x => new { x.DesignId, x.ReferenceType });
    }
}

public class DesignStoneConfiguration : IEntityTypeConfiguration<DesignStone>
{
    public void Configure(EntityTypeBuilder<DesignStone> b)
    {
        b.ToTable("DesignStones", "design");
        b.HasKey(x => x.Id);
        b.Property(x => x.DesignId).IsRequired();
        b.Property(x => x.StoneId).IsRequired();
        b.Property(x => x.StoneName).HasMaxLength(100).IsRequired();
        b.Property(x => x.ShapeId).IsRequired();
        b.Property(x => x.ShapeName).HasMaxLength(100).IsRequired();
        b.Property(x => x.SizeId).IsRequired();
        b.Property(x => x.SizeName).HasMaxLength(100).IsRequired();
        b.Property(x => x.ColorId).IsRequired();
        b.Property(x => x.ColorName).HasMaxLength(100).IsRequired();
        b.Property(x => x.ClarityId).IsRequired();
        b.Property(x => x.ClarityName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Quantity).HasPrecision(18, 4).IsRequired();
        b.Property(x => x.IsDefault).HasDefaultValue(false);
        b.Property(x => x.Sequence).IsRequired();
        b.HasIndex(x => new { x.DesignId, x.Sequence });
    }
}

public class DesignMetalConfiguration : IEntityTypeConfiguration<DesignMetal>
{
    public void Configure(EntityTypeBuilder<DesignMetal> b)
    {
        b.ToTable("DesignMetals", "design");
        b.HasKey(x => x.Id);
        b.Property(x => x.DesignId).IsRequired();
        b.Property(x => x.MetalId).IsRequired();
        b.Property(x => x.MetalName).HasMaxLength(100).IsRequired();
        b.Property(x => x.KaratId).IsRequired();
        b.Property(x => x.KaratName).HasMaxLength(50).IsRequired();
        b.Property(x => x.ToneId).IsRequired();
        b.Property(x => x.ToneName).HasMaxLength(100).IsRequired();
        b.Property(x => x.IsDefault).HasDefaultValue(false);
        b.Property(x => x.Sequence).IsRequired();
        b.HasIndex(x => new { x.DesignId, x.Sequence });
    }
}

public class DesignFindingConfiguration : IEntityTypeConfiguration<DesignFinding>
{
    public void Configure(EntityTypeBuilder<DesignFinding> b)
    {
        b.ToTable("DesignFindings", "design");
        b.HasKey(x => x.Id);
        b.Property(x => x.DesignId).IsRequired();
        b.Property(x => x.FindingType).HasMaxLength(100).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.Quantity).HasPrecision(18, 4).IsRequired();
        b.Property(x => x.UOM).HasMaxLength(20).IsRequired();
        b.Property(x => x.Sequence).IsRequired();
        b.HasIndex(x => new { x.DesignId, x.Sequence });
    }
}

public class DesignImageConfiguration : IEntityTypeConfiguration<DesignImage>
{
    public void Configure(EntityTypeBuilder<DesignImage> b)
    {
        b.ToTable("DesignImages", "design");
        b.HasKey(x => x.Id);
        b.Property(x => x.DesignId).IsRequired();
        b.Property(x => x.MediaType).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.FileName).HasMaxLength(500).IsRequired();
        b.Property(x => x.BlobUrl).HasMaxLength(2000);
        b.Property(x => x.IsMain).HasDefaultValue(false);
        b.Property(x => x.Sequence).IsRequired();
        b.Property(x => x.UploadedAt).IsRequired();
        b.Property(x => x.UploadedBy).IsRequired();
        b.HasIndex(x => new { x.DesignId, x.IsMain });
    }
}

public class DesignDimensionConfiguration : IEntityTypeConfiguration<DesignDimension>
{
    public void Configure(EntityTypeBuilder<DesignDimension> b)
    {
        b.ToTable("DesignDimensions", "design");
        b.HasKey(x => x.Id);
        b.Property(x => x.DesignId).IsRequired();
        b.Property(x => x.DimensionType).HasConversion<string>().HasMaxLength(50).IsRequired();
        b.Property(x => x.Size).HasMaxLength(50);
        b.Property(x => x.Width).HasPrecision(18, 4);
        b.Property(x => x.Height).HasPrecision(18, 4);
        b.Property(x => x.Thickness).HasPrecision(18, 4);
        b.Property(x => x.Length).HasPrecision(18, 4);
        b.Property(x => x.InnerDiameter).HasPrecision(18, 4);
        b.Property(x => x.OuterDiameter).HasPrecision(18, 4);
        b.Property(x => x.UOM).HasMaxLength(10).HasDefaultValue("mm");
        b.HasIndex(x => new { x.DesignId, x.DimensionType }).IsUnique();
    }
}
