using DVN.EOS.Commercial.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVN.EOS.Web.Infrastructure.Persistence.Configurations;

public class RFQConfiguration : IEntityTypeConfiguration<RFQ>
{
    public void Configure(EntityTypeBuilder<RFQ> b)
    {
        b.ToTable("RFQs", "commercial");
        b.HasKey(x => x.Id);
        b.Property(x => x.RFQNumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.Source).HasMaxLength(50).HasDefaultValue("Manual");
        b.Property(x => x.Title).HasMaxLength(300).IsRequired();
        b.Property(x => x.Description).HasColumnType("nvarchar(max)");
        b.Property(x => x.ProductCategory).HasMaxLength(100);
        b.Property(x => x.TargetCurrency).HasMaxLength(3);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.LostReason).HasMaxLength(500);
        b.Property(x => x.NoBidReason).HasMaxLength(500);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasMany(x => x.NegotiationRounds).WithOne().HasForeignKey("RFQId").OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.NegotiationRounds).HasField("_negotiationRounds").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.TenantId, x.RFQNumber }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.Status, x.IsDeleted });
        b.HasIndex(x => new { x.TenantId, x.CustomerId, x.IsDeleted });
        b.Ignore(x => x.DomainEvents);
    }
}

public class NegotiationRoundConfiguration : IEntityTypeConfiguration<NegotiationRound>
{
    public void Configure(EntityTypeBuilder<NegotiationRound> b)
    {
        b.ToTable("NegotiationRounds", "commercial");
        b.HasKey(x => x.Id);
        b.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        b.Property(x => x.Notes).HasColumnType("nvarchar(max)");
        b.HasIndex(x => new { x.RFQId, x.RoundNumber });
    }
}

public class QuotationConfiguration : IEntityTypeConfiguration<Quotation>
{
    public void Configure(EntityTypeBuilder<Quotation> b)
    {
        b.ToTable("Quotations", "commercial");
        b.HasKey(x => x.Id);
        b.Property(x => x.QuotationNumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        b.Property(x => x.PaymentTerms).HasMaxLength(200);
        b.Property(x => x.DeliveryTerms).HasMaxLength(200);
        b.Property(x => x.Notes).HasColumnType("nvarchar(max)");
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        b.HasMany(x => x.LineItems).WithOne().HasForeignKey("QuotationId").OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.LineItems).HasField("_lineItems").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.TenantId, x.QuotationNumber }).IsUnique();
        b.HasIndex(x => x.RFQId);
        b.Ignore(x => x.DomainEvents);
        b.Ignore(x => x.IsExpired);
    }
}

public class QuotationLineItemConfiguration : IEntityTypeConfiguration<QuotationLineItem>
{
    public void Configure(EntityTypeBuilder<QuotationLineItem> b)
    {
        b.ToTable("QuotationLineItems", "commercial");
        b.HasKey(x => x.Id);
        b.Property(x => x.ProductDescription).HasMaxLength(500).IsRequired();
        b.Property(x => x.MetalSpec).HasMaxLength(300);
        b.Property(x => x.StoneSpec).HasMaxLength(300);
        b.Property(x => x.FinishType).HasMaxLength(100);
        b.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
    }
}

public class ProformaInvoiceConfiguration : IEntityTypeConfiguration<ProformaInvoice>
{
    public void Configure(EntityTypeBuilder<ProformaInvoice> b)
    {
        b.ToTable("ProformaInvoices", "commercial");
        b.HasKey(x => x.Id);
        b.Property(x => x.PINumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        b.Property(x => x.PaymentTerms).HasMaxLength(200);
        b.Property(x => x.BankingDetails).HasColumnType("nvarchar(max)");
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        b.HasMany(x => x.LineItems).WithOne().HasForeignKey("PIId").OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.LineItems).HasField("_lineItems").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.TenantId, x.PINumber }).IsUnique();
        b.Ignore(x => x.DomainEvents);
        b.Ignore(x => x.IsExpired);
    }
}

public class PILineItemConfiguration : IEntityTypeConfiguration<PILineItem>
{
    public void Configure(EntityTypeBuilder<PILineItem> b)
    {
        b.ToTable("PILineItems", "commercial");
        b.HasKey(x => x.Id);
        b.Property(x => x.ProductDescription).HasMaxLength(500).IsRequired();
        b.Property(x => x.MetalSpec).HasMaxLength(300);
        b.Property(x => x.StoneSpec).HasMaxLength(300);
        b.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
    }
}

public class SalesOrderConfiguration : IEntityTypeConfiguration<SalesOrder>
{
    public void Configure(EntityTypeBuilder<SalesOrder> b)
    {
        b.ToTable("SalesOrders", "commercial");
        b.HasKey(x => x.Id);
        b.Property(x => x.OrderNumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        b.Property(x => x.PaymentTerms).HasMaxLength(200);
        b.Property(x => x.SpecialInstructions).HasColumnType("nvarchar(max)");
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.CancellationReason).HasMaxLength(500);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasMany(x => x.LineItems).WithOne().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Amendments).WithOne().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.LineItems).HasField("_lineItems").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(x => x.Amendments).HasField("_amendments").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.TenantId, x.OrderNumber }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.Status, x.IsDeleted });
        b.HasIndex(x => new { x.TenantId, x.CustomerId, x.IsDeleted });
        b.Ignore(x => x.DomainEvents);
    }
}

public class OrderLineItemConfiguration : IEntityTypeConfiguration<OrderLineItem>
{
    public void Configure(EntityTypeBuilder<OrderLineItem> b)
    {
        b.ToTable("OrderLineItems", "commercial");
        b.HasKey(x => x.Id);
        b.Property(x => x.ProductDescription).HasMaxLength(500).IsRequired();
        b.Property(x => x.MetalSpec).HasMaxLength(300);
        b.Property(x => x.StoneSpec).HasMaxLength(300);
        b.Property(x => x.FinishType).HasMaxLength(100);
        b.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        b.Property(x => x.ProductionStatus).HasMaxLength(50);
    }
}

public class OrderAmendmentConfiguration : IEntityTypeConfiguration<OrderAmendment>
{
    public void Configure(EntityTypeBuilder<OrderAmendment> b)
    {
        b.ToTable("OrderAmendments", "commercial");
        b.HasKey(x => x.Id);
        b.Property(x => x.AmendmentType).HasMaxLength(100).IsRequired();
        b.Property(x => x.FieldChanged).HasMaxLength(200);
        b.Property(x => x.PreviousValue).HasColumnType("nvarchar(max)");
        b.Property(x => x.NewValue).HasColumnType("nvarchar(max)");
        b.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.RejectionReason).HasMaxLength(1000);
        b.HasIndex(x => x.OrderId);
    }
}
