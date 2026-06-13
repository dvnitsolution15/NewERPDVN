using DVN.EOS.Web.Infrastructure.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVN.EOS.Web.Infrastructure.Persistence.Configurations;

public class SalesSequenceConfiguration : IEntityTypeConfiguration<SalesSequence>
{
    public void Configure(EntityTypeBuilder<SalesSequence> b)
    {
        b.ToTable("Sequences", "sales");
        b.HasKey(x => x.SequenceId);
        b.Property(x => x.SequenceCode).HasMaxLength(20).IsRequired();
        b.Property(x => x.Prefix).HasMaxLength(20);
        b.HasIndex(x => x.SequenceCode).IsUnique();
    }
}

public class SalesInquiryConfiguration : IEntityTypeConfiguration<SalesInquiry>
{
    public void Configure(EntityTypeBuilder<SalesInquiry> b)
    {
        b.ToTable("Inquiries", "sales");
        b.HasKey(x => x.InquiryId);
        b.Property(x => x.InquiryNo).HasMaxLength(30).IsRequired();
        b.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
        b.Property(x => x.CustomerEmail).HasMaxLength(200);
        b.Property(x => x.CustomerPhone).HasMaxLength(50);
        b.Property(x => x.CustomerCompany).HasMaxLength(200);
        b.Property(x => x.Source).HasMaxLength(30).HasDefaultValue("Manual");
        b.Property(x => x.Status).HasMaxLength(30).HasDefaultValue("New");
        b.Property(x => x.Notes).HasColumnType("nvarchar(max)");
        b.Property(x => x.RfqId);
        b.HasIndex(x => new { x.TenantId, x.InquiryNo }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.Status });
        b.HasIndex(x => x.RfqId);
        b.HasMany(x => x.Specs).WithOne().HasForeignKey(s => s.InquiryId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Images).WithOne().HasForeignKey(i => i.InquiryId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class SalesInquiryImageConfiguration : IEntityTypeConfiguration<SalesInquiryImage>
{
    public void Configure(EntityTypeBuilder<SalesInquiryImage> b)
    {
        b.ToTable("InquiryImages", "sales");
        b.HasKey(x => x.ImageId);
        b.Property(x => x.FileName).HasMaxLength(300).IsRequired();
        b.Property(x => x.StoredPath).HasMaxLength(500).IsRequired();
        b.Property(x => x.Caption).HasMaxLength(500);
        b.Property(x => x.ContentType).HasMaxLength(100).HasDefaultValue("image/jpeg");
        b.Property(x => x.FileSizeBytes);
        b.Property(x => x.SpecId);
        b.HasIndex(x => x.InquiryId);
        b.HasIndex(x => x.SpecId);
        b.HasOne<SalesInquirySpec>().WithMany().HasForeignKey(i => i.SpecId)
            .OnDelete(DeleteBehavior.ClientSetNull).IsRequired(false);
    }
}

public class SalesInquirySpecConfiguration : IEntityTypeConfiguration<SalesInquirySpec>
{
    public void Configure(EntityTypeBuilder<SalesInquirySpec> b)
    {
        b.ToTable("InquirySpecs", "sales");
        b.HasKey(x => x.SpecId);
        b.Property(x => x.DesignSKU).HasMaxLength(20);
        b.Property(x => x.DesignTitle).HasMaxLength(300);
        b.Property(x => x.CategoryName).HasMaxLength(100);
        b.Property(x => x.MetalName).HasMaxLength(50);
        b.Property(x => x.KaratName).HasMaxLength(20);
        b.Property(x => x.ToneName).HasMaxLength(50);
        b.Property(x => x.Size).HasMaxLength(30);
        b.Property(x => x.Unit).HasMaxLength(10).HasDefaultValue("Pcs");
        b.Property(x => x.SpecNotes).HasMaxLength(500);
        b.Property(x => x.TargetPricePerPcUSD).HasPrecision(18, 4);
    }
}

public class SalesQuotationConfiguration : IEntityTypeConfiguration<SalesQuotation>
{
    public void Configure(EntityTypeBuilder<SalesQuotation> b)
    {
        b.ToTable("Quotations", "sales");
        b.HasKey(x => x.QuotationId);
        b.Property(x => x.QuotationNo).HasMaxLength(20).IsRequired();
        b.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
        b.Property(x => x.CustomerEmail).HasMaxLength(200);
        b.Property(x => x.Currency).HasMaxLength(3).HasDefaultValue("USD");
        b.Property(x => x.ExchangeRateINR).HasPrecision(18, 4);
        b.Property(x => x.SubTotalINR).HasPrecision(18, 4);
        b.Property(x => x.SubTotalUSD).HasPrecision(18, 4);
        b.Property(x => x.DiscountPct).HasPrecision(8, 4);
        b.Property(x => x.TotalValueINR).HasPrecision(18, 4);
        b.Property(x => x.TotalValueUSD).HasPrecision(18, 4);
        b.Property(x => x.PaymentTerms).HasMaxLength(500);
        b.Property(x => x.DeliveryTerms).HasMaxLength(500);
        b.Property(x => x.Remarks).HasColumnType("nvarchar(max)");
        b.Property(x => x.Status).HasMaxLength(20).HasDefaultValue("Draft");
        b.HasIndex(x => new { x.TenantId, x.QuotationNo }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.Status });
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.QuotationId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class SalesQuotationLineConfiguration : IEntityTypeConfiguration<SalesQuotationLine>
{
    public void Configure(EntityTypeBuilder<SalesQuotationLine> b)
    {
        b.ToTable("QuotationLines", "sales");
        b.HasKey(x => x.LineId);
        b.Property(x => x.DesignSKU).HasMaxLength(50);
        b.Property(x => x.Description).HasMaxLength(500).IsRequired();
        b.Property(x => x.ImageUrl).HasMaxLength(500);
        b.Property(x => x.MetalSpec).HasMaxLength(200);
        b.Property(x => x.StoneSpec).HasMaxLength(500);
        b.Property(x => x.Size).HasMaxLength(30);
        b.Property(x => x.Unit).HasMaxLength(10).HasDefaultValue("Pcs");
        b.Property(x => x.NetWeightGrams).HasPrecision(12, 4);
        b.Property(x => x.TotalWeightGrams).HasPrecision(12, 4);
        b.Property(x => x.UnitPriceINR).HasPrecision(18, 4);
        b.Property(x => x.UnitPriceUSD).HasPrecision(18, 4);
        b.Property(x => x.TotalPriceINR).HasPrecision(18, 4);
        b.Property(x => x.TotalPriceUSD).HasPrecision(18, 4);
        b.Property(x => x.CadChargesUSD).HasPrecision(18, 4).HasDefaultValue(0m);
        b.Property(x => x.CamChargesUSD).HasPrecision(18, 4).HasDefaultValue(0m);
        b.Property(x => x.SiliconMouldChargesUSD).HasPrecision(18, 4).HasDefaultValue(0m);
        b.Property(x => x.SilverMasterChargesUSD).HasPrecision(18, 4).HasDefaultValue(0m);
        b.Property(x => x.RubberMouldChargesUSD).HasPrecision(18, 4).HasDefaultValue(0m);
        b.Property(x => x.FinalDieChargesUSD).HasPrecision(18, 4).HasDefaultValue(0m);
        b.Property(x => x.StoneCostUSD).HasPrecision(18, 4).HasDefaultValue(0m);
        b.Property(x => x.ChainCostUSD).HasPrecision(18, 4).HasDefaultValue(0m);
        b.Property(x => x.FindingsCostUSD).HasPrecision(18, 4).HasDefaultValue(0m);
        b.Property(x => x.StoneDetails).HasMaxLength(2000);
        b.Property(x => x.ChainDetails).HasMaxLength(2000);
        b.Property(x => x.FindingsDetails).HasMaxLength(2000);
    }
}

public class SalesProformaInvoiceConfiguration : IEntityTypeConfiguration<SalesProformaInvoice>
{
    public void Configure(EntityTypeBuilder<SalesProformaInvoice> b)
    {
        b.ToTable("ProformaInvoices", "sales");
        b.HasKey(x => x.PIId);
        b.Property(x => x.PINo).HasMaxLength(30).IsRequired();
        b.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
        b.Property(x => x.CustomerAddress).HasMaxLength(500);
        b.Property(x => x.CustomerCity).HasMaxLength(100);
        b.Property(x => x.CustomerCountry).HasMaxLength(100);
        b.Property(x => x.Currency).HasMaxLength(3).HasDefaultValue("USD");
        b.Property(x => x.ExchangeRateINR).HasPrecision(18, 4);
        b.Property(x => x.SubTotalUSD).HasPrecision(18, 4);
        b.Property(x => x.ShippingChargesUSD).HasPrecision(18, 4);
        b.Property(x => x.OtherChargesUSD).HasPrecision(18, 4);
        b.Property(x => x.TotalPayableUSD).HasPrecision(18, 4);
        b.Property(x => x.AdvanceRequiredPct).HasPrecision(8, 4);
        b.Property(x => x.AdvanceAmountUSD).HasPrecision(18, 4);
        b.Property(x => x.BalanceDueUSD).HasPrecision(18, 4);
        b.Property(x => x.PaymentTerms).HasMaxLength(500);
        b.Property(x => x.BankingDetails).HasColumnType("nvarchar(max)");
        b.Property(x => x.ShippingTerms).HasMaxLength(100);
        b.Property(x => x.PortOfLoading).HasMaxLength(100);
        b.Property(x => x.PortOfDischarge).HasMaxLength(100);
        b.Property(x => x.Status).HasMaxLength(20).HasDefaultValue("Draft");
        b.Property(x => x.Notes).HasColumnType("nvarchar(max)");
        b.HasIndex(x => new { x.TenantId, x.PINo }).IsUnique();
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.PIId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class SalesPILineConfiguration : IEntityTypeConfiguration<SalesPILine>
{
    public void Configure(EntityTypeBuilder<SalesPILine> b)
    {
        b.ToTable("PILines", "sales");
        b.HasKey(x => x.PILineId);
        b.Property(x => x.DesignSKU).HasMaxLength(20);
        b.Property(x => x.Description).HasMaxLength(500).IsRequired();
        b.Property(x => x.MetalSpec).HasMaxLength(200);
        b.Property(x => x.StoneSpec).HasMaxLength(500);
        b.Property(x => x.Size).HasMaxLength(30);
        b.Property(x => x.Unit).HasMaxLength(10).HasDefaultValue("Pcs");
        b.Property(x => x.NetWeightGrams).HasPrecision(12, 4);
        b.Property(x => x.PackingWeightGrams).HasPrecision(12, 4);
        b.Property(x => x.UnitPriceUSD).HasPrecision(18, 4);
        b.Property(x => x.TotalPriceUSD).HasPrecision(18, 4);
        b.Property(x => x.HSCode).HasMaxLength(20);
    }
}

public class PIQuotationConfiguration : IEntityTypeConfiguration<PIQuotation>
{
    public void Configure(EntityTypeBuilder<PIQuotation> b)
    {
        b.ToTable("PIQuotations", "sales");
        b.HasKey(x => new { x.PIId, x.QuotationId });
        b.HasOne(x => x.PI)
            .WithMany(p => p.Quotations)
            .HasForeignKey(x => x.PIId)
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Quotation)
            .WithMany()
            .HasForeignKey(x => x.QuotationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class DvnOrderConfiguration : IEntityTypeConfiguration<DvnOrder>
{
    public void Configure(EntityTypeBuilder<DvnOrder> b)
    {
        b.ToTable("Orders", "sales");
        b.HasKey(x => x.DvnOrderId);
        b.Property(x => x.OrderNo).HasMaxLength(30).IsRequired();
        b.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(3).HasDefaultValue("USD");
        b.Property(x => x.ExchangeRateINR).HasPrecision(18, 4);
        b.Property(x => x.TotalValueUSD).HasPrecision(18, 4);
        b.Property(x => x.AdvancePaidUSD).HasPrecision(18, 4);
        b.Property(x => x.BalanceDueUSD).HasPrecision(18, 4);
        b.Property(x => x.Status).HasMaxLength(30).HasDefaultValue("Confirmed");
        b.Property(x => x.SpecialInstructions).HasColumnType("nvarchar(max)");
        b.Property(x => x.CancellationReason).HasMaxLength(500);
        b.HasIndex(x => new { x.TenantId, x.OrderNo }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.Status });
        b.HasIndex(x => x.PIId).IsUnique();
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.DvnOrderId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class DvnOrderLineConfiguration : IEntityTypeConfiguration<DvnOrderLine>
{
    public void Configure(EntityTypeBuilder<DvnOrderLine> b)
    {
        b.ToTable("OrderLines", "sales");
        b.HasKey(x => x.OrderLineId);
        b.Property(x => x.DesignSKU).HasMaxLength(20);
        b.Property(x => x.Description).HasMaxLength(500).IsRequired();
        b.Property(x => x.MetalSpec).HasMaxLength(200);
        b.Property(x => x.StoneSpec).HasMaxLength(500);
        b.Property(x => x.Size).HasMaxLength(30);
        b.Property(x => x.Unit).HasMaxLength(10).HasDefaultValue("Pcs");
        b.Property(x => x.NetWeightGrams).HasPrecision(12, 4);
        b.Property(x => x.PackingWeightGrams).HasPrecision(12, 4);
        b.Property(x => x.UnitPriceUSD).HasPrecision(18, 4);
        b.Property(x => x.TotalPriceUSD).HasPrecision(18, 4);
        b.Property(x => x.ProductionStatus).HasMaxLength(30).HasDefaultValue("Pending");
    }
}


