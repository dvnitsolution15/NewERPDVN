using DVN.EOS.MES.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVN.EOS.Web.Infrastructure.Persistence.Configurations;

public class RoutingTemplateConfiguration : IEntityTypeConfiguration<RoutingTemplate>
{
    public void Configure(EntityTypeBuilder<RoutingTemplate> b)
    {
        b.ToTable("RoutingTemplates", "mes");
        b.HasKey(x => x.Id);
        b.Property(x => x.RoutingCode).HasMaxLength(50).IsRequired();
        b.Property(x => x.RoutingName).HasMaxLength(200).IsRequired();
        b.Property(x => x.ProductCategory).HasMaxLength(100).IsRequired();
        b.Property(x => x.Notes).HasMaxLength(500);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasMany(x => x.Stages).WithOne().HasForeignKey("RoutingId").OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Stages).HasField("_stages").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Ignore(x => x.DomainEvents);
    }
}

public class RoutingStageConfiguration : IEntityTypeConfiguration<RoutingStage>
{
    public void Configure(EntityTypeBuilder<RoutingStage> b)
    {
        b.ToTable("RoutingStages", "mes");
        b.HasKey(x => x.Id);
        b.Property(x => x.StageCode).HasMaxLength(50).IsRequired();
        b.Property(x => x.StageName).HasMaxLength(200).IsRequired();
        b.Property(x => x.WorkCenterType).HasMaxLength(100);
        b.HasIndex(x => new { x.RoutingId, x.Sequence }).IsUnique();
    }
}

public class ProductionOrderConfiguration : IEntityTypeConfiguration<ProductionOrder>
{
    public void Configure(EntityTypeBuilder<ProductionOrder> b)
    {
        b.ToTable("ProductionOrders", "mes");
        b.HasKey(x => x.Id);
        b.Property(x => x.PONumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.Priority).HasMaxLength(20).HasDefaultValue("Normal");
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.HoldReason).HasMaxLength(500);
        b.Property(x => x.CancellationReason).HasMaxLength(500);
        b.Property(x => x.Notes).HasColumnType("nvarchar(max)");
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasMany(x => x.JobCards).WithOne().HasForeignKey("ProductionOrderId").OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.JobCards).HasField("_jobCards").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.TenantId, x.PONumber }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.Status, x.IsDeleted });
        b.HasIndex(x => x.SalesOrderId);
        b.Ignore(x => x.DomainEvents);
        b.Ignore(x => x.CurrentJobCard);
        b.Ignore(x => x.AllJobCardsComplete);
    }
}

public class JobCardConfiguration : IEntityTypeConfiguration<JobCard>
{
    public void Configure(EntityTypeBuilder<JobCard> b)
    {
        b.ToTable("JobCards", "mes");
        b.HasKey(x => x.Id);
        b.Property(x => x.StageName).HasMaxLength(200).IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.HoldReason).HasMaxLength(500);
        b.Property(x => x.Notes).HasColumnType("nvarchar(max)");
        b.Property(x => x.WorkerName).HasMaxLength(200);
        b.Property(x => x.Department).HasMaxLength(100);
        b.Property(x => x.IssueWeightGrams).HasColumnType("decimal(10,4)");
        b.Property(x => x.FindingWeightGrams).HasColumnType("decimal(10,4)");
        b.Property(x => x.StoneWeightCarats).HasColumnType("decimal(10,4)");
        b.Property(x => x.QCOkWeightGrams).HasColumnType("decimal(10,4)");
        b.Property(x => x.QCRejectWeightGrams).HasColumnType("decimal(10,4)");
        b.Property(x => x.ScrapWeightGrams).HasColumnType("decimal(10,4)");
        b.Property(x => x.DustWeightGrams).HasColumnType("decimal(10,4)");
        b.Property(x => x.LossWeightGrams).HasColumnType("decimal(10,4)");
        b.HasMany(x => x.Employees).WithOne().HasForeignKey("JobCardId").OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Media).WithOne().HasForeignKey("JobCardId").OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Employees).HasField("_employees").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(x => x.Media).HasField("_media").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.ProductionOrderId, x.Sequence });
        b.HasIndex(x => new { x.TenantId, x.Status });
    }
}

public class JobCardEmployeeConfiguration : IEntityTypeConfiguration<JobCardEmployee>
{
    public void Configure(EntityTypeBuilder<JobCardEmployee> b)
    {
        b.ToTable("JobCardEmployees", "mes");
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.JobCardId, x.EmployeeId }).IsUnique();
    }
}

public class ProductionMediaConfiguration : IEntityTypeConfiguration<ProductionMedia>
{
    public void Configure(EntityTypeBuilder<ProductionMedia> b)
    {
        b.ToTable("ProductionMedia", "mes");
        b.HasKey(x => x.Id);
        b.Property(x => x.MediaType).HasMaxLength(50).IsRequired();
        b.Property(x => x.StageName).HasMaxLength(200);
        b.Property(x => x.BlobUri).HasMaxLength(2000).IsRequired();
        b.Property(x => x.ThumbnailBlobUri).HasMaxLength(2000);
        b.HasIndex(x => new { x.ProductionOrderId, x.JobCardId });
    }
}
