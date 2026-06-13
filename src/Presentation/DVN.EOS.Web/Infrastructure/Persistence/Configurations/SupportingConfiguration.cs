using DVN.EOS.Commission.Domain;
using DVN.EOS.CustomerRelations.Domain;
using DVN.EOS.Documents.Domain;
using DVN.EOS.Finance.Domain;
using DVN.EOS.HumanResources.Domain;
using DVN.EOS.Intelligence.Domain;
using DVN.EOS.Integration.Domain;
using DVN.EOS.Inventory.Domain;
using DVN.EOS.Notifications.Domain;
using DVN.EOS.Procurement.Domain;
using DVN.EOS.Quality.Domain;
using DVN.EOS.Shipping.Domain;
using DVN.EOS.Workflow.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

// ── Inventory Extensions (Phase 1) ──────────────────────────

namespace DVN.EOS.Web.Infrastructure.Persistence.Configurations;

// ── Procurement ─────────────────────────────────────────────
public class VendorConfiguration : IEntityTypeConfiguration<Vendor>
{
    public void Configure(EntityTypeBuilder<Vendor> b)
    {
        b.ToTable("Vendors", "procurement");
        b.HasKey(x => x.Id);
        b.Property(x => x.VendorCode).HasMaxLength(50).IsRequired();
        b.Property(x => x.LegalName).HasMaxLength(300).IsRequired();
        b.Property(x => x.TradeName).HasMaxLength(300);
        b.Property(x => x.Category).HasMaxLength(100);
        b.Property(x => x.Country).HasMaxLength(100);
        b.Property(x => x.CurrencyCode).HasMaxLength(3).HasDefaultValue("USD");
        b.Property(x => x.PaymentTerms).HasMaxLength(200);
        b.Property(x => x.TaxId).HasMaxLength(100);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasIndex(x => new { x.TenantId, x.VendorCode }).IsUnique().HasFilter("[IsDeleted]=0");
        b.Ignore(x => x.DomainEvents);
    }
}

// ── Inventory ────────────────────────────────────────────────
public class StockBalanceConfiguration : IEntityTypeConfiguration<DVN.EOS.Inventory.Domain.StockBalance>
{
    public void Configure(EntityTypeBuilder<DVN.EOS.Inventory.Domain.StockBalance> b)
    {
        b.ToTable("StockBalances", "inventory");
        b.HasKey(x => x.Id);
        b.Property(x => x.CurrentQty).HasPrecision(14, 4);
        b.Property(x => x.CurrentWeightGrams).HasPrecision(14, 4);
        b.Property(x => x.CurrentWeightCarats).HasPrecision(14, 4);
        b.Property(x => x.CurrentPureGrams).HasPrecision(14, 4);
        b.Property(x => x.ReservedQty).HasPrecision(14, 4);
        b.Property(x => x.ReservedWeightGrams).HasPrecision(14, 4);
        b.Property(x => x.ReservedWeightCarats).HasPrecision(14, 4);
        b.Property(x => x.ReservedPureGrams).HasPrecision(14, 4);
        b.Property(x => x.AverageCost).HasPrecision(18, 4);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasIndex(x => new { x.TenantId, x.ItemId, x.LocationId }).IsUnique();
        b.Ignore(x => x.AvailableQty);
        b.Ignore(x => x.AvailableWeightGrams);
        b.Ignore(x => x.AvailableWeightCarats);
        b.Ignore(x => x.AvailablePureGrams);
    }
}

public class InventoryItemConfiguration : IEntityTypeConfiguration<InventoryItem>
{
    public void Configure(EntityTypeBuilder<InventoryItem> b)
    {
        b.ToTable("InventoryItems", "inventory");
        b.HasKey(x => x.Id);
        b.Property(x => x.ItemCode).HasMaxLength(50).IsRequired();
        b.Property(x => x.ItemName).HasMaxLength(300).IsRequired();
        b.Property(x => x.Category).HasMaxLength(100).IsRequired();
        b.Property(x => x.SubCategory).HasMaxLength(100);
        b.Property(x => x.UOM).HasMaxLength(20).IsRequired();
        b.Property(x => x.TrackingType).HasMaxLength(50).HasDefaultValue("Quantity");
        b.Property(x => x.MetalType).HasMaxLength(50);
        b.Property(x => x.HSCode).HasMaxLength(20);
        b.Property(x => x.BarcodeValue).HasMaxLength(100);
        b.Property(x => x.QRCodeValue).HasMaxLength(200);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        // Phase 1 jewelry-grade extensions
        b.Property(x => x.ItemType).HasConversion<string>().HasMaxLength(30).HasDefaultValueSql("'Consumable'");
        b.Property(x => x.FinenessPpM).HasPrecision(6, 1);
        b.Property(x => x.BaseUnit).HasConversion<string>().HasMaxLength(10).HasDefaultValueSql("'Piece'");
        b.Property(x => x.CostUnit).HasConversion<string>().HasMaxLength(15).HasDefaultValueSql("'PerPiece'");
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasIndex(x => new { x.TenantId, x.ItemCode }).IsUnique().HasFilter("[IsDeleted]=0");
        b.HasIndex(x => new { x.TenantId, x.ItemType });
        b.Ignore(x => x.DomainEvents);
    }
}

// ── Quality ─────────────────────────────────────────────────
public class QualityInspectionConfiguration : IEntityTypeConfiguration<QualityInspection>
{
    public void Configure(EntityTypeBuilder<QualityInspection> b)
    {
        b.ToTable("QualityInspections", "quality");
        b.HasKey(x => x.Id);
        b.Property(x => x.InspectionType).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.AQLLevel).HasMaxLength(20);
        b.Property(x => x.OverallResult).HasConversion<string>().HasMaxLength(30);
        b.Property(x => x.ConditionalPassReason).HasMaxLength(1000);
        b.HasMany(x => x.Criteria).WithOne().HasForeignKey("InspectionId").OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Defects).WithOne().HasForeignKey("InspectionId").OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.ProductionOrderId });
        b.HasIndex(x => new { x.GRNId });
        b.Ignore(x => x.DomainEvents);
    }
}

public class InspectionCriterionConfiguration : IEntityTypeConfiguration<InspectionCriterion>
{
    public void Configure(EntityTypeBuilder<InspectionCriterion> b)
    {
        b.ToTable("InspectionCriteria", "quality");
        b.HasKey(x => x.Id);
        b.Property(x => x.CriterionName).HasMaxLength(200).IsRequired();
        b.Property(x => x.CriterionType).HasMaxLength(100).IsRequired();
        b.Property(x => x.ExpectedValue).HasMaxLength(200);
        b.Property(x => x.ActualValue).HasMaxLength(200);
        b.Property(x => x.Result).HasMaxLength(20).IsRequired();
        b.Property(x => x.Notes).HasMaxLength(500);
    }
}

public class DefectFoundConfiguration : IEntityTypeConfiguration<DefectFound>
{
    public void Configure(EntityTypeBuilder<DefectFound> b)
    {
        b.ToTable("DefectsFound", "quality");
        b.HasKey(x => x.Id);
        b.Property(x => x.Notes).HasMaxLength(500);
        b.HasIndex(x => new { x.InspectionId, x.DefectId });
    }
}

public class DefectMasterConfiguration : IEntityTypeConfiguration<DefectMaster>
{
    public void Configure(EntityTypeBuilder<DefectMaster> b)
    {
        b.ToTable("DefectMaster", "quality");
        b.HasKey(x => x.Id);
        b.Property(x => x.DefectCode).HasMaxLength(50).IsRequired();
        b.Property(x => x.DefectName).HasMaxLength(200).IsRequired();
        b.Property(x => x.Category).HasMaxLength(100).IsRequired();
        b.Property(x => x.Severity).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasIndex(x => new { x.TenantId, x.DefectCode }).IsUnique().HasFilter("[IsDeleted]=0");
        b.Ignore(x => x.DomainEvents);
    }
}

public class CAPAConfiguration : IEntityTypeConfiguration<CAPA>
{
    public void Configure(EntityTypeBuilder<CAPA> b)
    {
        b.ToTable("CAPAs", "quality");
        b.HasKey(x => x.Id);
        b.Property(x => x.CAPANumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.DefectType).HasMaxLength(200).IsRequired();
        b.Property(x => x.OriginStage).HasMaxLength(200);
        b.Property(x => x.RootCauseAnalysis).HasColumnType("nvarchar(max)");
        b.Property(x => x.CorrectiveAction).HasColumnType("nvarchar(max)");
        b.Property(x => x.PreventiveAction).HasColumnType("nvarchar(max)");
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.ClosureEvidence).HasColumnType("nvarchar(max)");
        b.HasIndex(x => new { x.TenantId, x.Status, x.TargetDate });
        b.Ignore(x => x.DomainEvents);
    }
}

// ── Shipping ────────────────────────────────────────────────
public class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> b)
    {
        b.ToTable("Shipments", "shipping");
        b.HasKey(x => x.Id);
        b.Property(x => x.ShipmentNumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.CarrierCode).HasMaxLength(20);
        b.Property(x => x.ServiceType).HasMaxLength(100);
        b.Property(x => x.TrackingNumber).HasMaxLength(100);
        b.Property(x => x.DeclaredCurrency).HasMaxLength(3).HasDefaultValue("USD");
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.DeliverySignedBy).HasMaxLength(200);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasIndex(x => new { x.TenantId, x.ShipmentNumber }).IsUnique().HasFilter("[IsDeleted]=0");
        b.HasIndex(x => new { x.TenantId, x.Status });
        b.Ignore(x => x.DomainEvents);
    }
}

// ── CRM ─────────────────────────────────────────────────────
public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> b)
    {
        b.ToTable("Customers", "crm");
        b.HasKey(x => x.Id);
        b.Property(x => x.CustomerCode).HasMaxLength(50).IsRequired();
        b.Property(x => x.LegalName).HasMaxLength(300).IsRequired();
        b.Property(x => x.TradeName).HasMaxLength(300);
        b.Property(x => x.CustomerType).HasMaxLength(100);
        b.Property(x => x.Tier).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Country).HasMaxLength(100);
        b.Property(x => x.CurrencyCode).HasMaxLength(3).HasDefaultValue("USD");
        b.Property(x => x.PaymentTerms).HasMaxLength(200);
        b.Property(x => x.CreditHoldReason).HasMaxLength(500);
        b.Property(x => x.TaxId).HasMaxLength(100);
        b.Property(x => x.Notes).HasColumnType("nvarchar(max)");
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasIndex(x => new { x.TenantId, x.CustomerCode }).IsUnique().HasFilter("[IsDeleted]=0");
        b.Ignore(x => x.DomainEvents);
        b.Ignore(x => x.CanReceiveDesignFiles);
    }
}

public class ComplaintConfiguration : IEntityTypeConfiguration<Complaint>
{
    public void Configure(EntityTypeBuilder<Complaint> b)
    {
        b.ToTable("Complaints", "crm");
        b.HasKey(x => x.Id);
        b.Property(x => x.ComplaintNumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.Source).HasMaxLength(50).HasDefaultValue("Internal");
        b.Property(x => x.ComplaintType).HasMaxLength(100).IsRequired();
        b.Property(x => x.Description).HasColumnType("nvarchar(max)");
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.ResolutionType).HasMaxLength(100);
        b.Property(x => x.ResolutionNotes).HasColumnType("nvarchar(max)");
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasIndex(x => new { x.TenantId, x.Status, x.IsDeleted });
        b.HasIndex(x => new { x.TenantId, x.CustomerId });
        b.Ignore(x => x.DomainEvents);
    }
}

// ── Finance ─────────────────────────────────────────────────
public class GoldLoanConfiguration : IEntityTypeConfiguration<DVN.EOS.Finance.Domain.GoldLoan>
{
    public void Configure(EntityTypeBuilder<DVN.EOS.Finance.Domain.GoldLoan> b)
    {
        b.ToTable("GoldLoans", "finance");
        b.HasKey(x => x.Id);
        b.Property(x => x.LoanReference).HasMaxLength(100).IsRequired();
        b.Property(x => x.LenderName).HasMaxLength(300).IsRequired();
        b.Property(x => x.MetalType).HasMaxLength(50).HasDefaultValue("Gold");
        b.Property(x => x.WeightBorrowedGrams).HasPrecision(12, 4);
        b.Property(x => x.WeightRepaidGrams).HasPrecision(12, 4);
        b.Property(x => x.Status).HasMaxLength(50).HasDefaultValue("Active");
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.Ignore(x => x.OutstandingWeightGrams);
        b.Ignore(x => x.DomainEvents);
    }
}

public class CustomerInvoiceConfiguration : IEntityTypeConfiguration<CustomerInvoice>
{
    public void Configure(EntityTypeBuilder<CustomerInvoice> b)
    {
        b.ToTable("CustomerInvoices", "finance");
        b.HasKey(x => x.Id);
        b.Property(x => x.InvoiceNumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.CurrencyCode).HasMaxLength(3).HasDefaultValue("USD");
        b.Property(x => x.PaymentTerms).HasMaxLength(200);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasIndex(x => new { x.TenantId, x.InvoiceNumber }).IsUnique().HasFilter("[IsDeleted]=0");
        b.HasIndex(x => new { x.TenantId, x.Status, x.DueDate });
        b.Ignore(x => x.OutstandingAmount);
        b.Ignore(x => x.DomainEvents);
    }
}

// ── HR ──────────────────────────────────────────────────────
public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> b)
    {
        b.ToTable("Employees", "hr");
        b.HasKey(x => x.Id);
        b.Property(x => x.EmployeeCode).HasMaxLength(50).IsRequired();
        b.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        b.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        b.Property(x => x.DepartmentCode).HasMaxLength(100);
        b.Property(x => x.Designation).HasMaxLength(200);
        b.Property(x => x.Grade).HasMaxLength(50);
        b.Property(x => x.EmploymentType).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.PersonalEmail).HasMaxLength(256);
        b.Property(x => x.Phone).HasMaxLength(50);
        b.Property(x => x.BankAccountNumber).HasMaxLength(50);
        b.Property(x => x.BankIFSC).HasMaxLength(20);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasIndex(x => new { x.TenantId, x.EmployeeCode }).IsUnique().HasFilter("[IsDeleted]=0");
        b.Ignore(x => x.FullName);
        b.Ignore(x => x.DomainEvents);
    }
}

// ── Commission ───────────────────────────────────────────────
public class CommissionRuleConfiguration : IEntityTypeConfiguration<CommissionRule>
{
    public void Configure(EntityTypeBuilder<CommissionRule> b)
    {
        b.ToTable("CommissionRules", "commission");
        b.HasKey(x => x.Id);
        b.Property(x => x.RuleName).HasMaxLength(200).IsRequired();
        b.Property(x => x.RuleType).HasMaxLength(100).IsRequired();
        b.Property(x => x.Basis).HasMaxLength(100).IsRequired();
        b.Property(x => x.ProductCategory).HasMaxLength(100);
        b.Property(x => x.CustomerTier).HasMaxLength(50);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Ignore(x => x.DomainEvents);
    }
}

// ── Intelligence ─────────────────────────────────────────────
public class KPISnapshotConfiguration : IEntityTypeConfiguration<KPISnapshot>
{
    public void Configure(EntityTypeBuilder<KPISnapshot> b)
    {
        b.ToTable("KPISnapshots", "intelligence");
        b.HasKey(x => x.Id);
        b.Property(x => x.KPICode).HasMaxLength(100).IsRequired();
        b.Property(x => x.KPIName).HasMaxLength(200).IsRequired();
        b.Property(x => x.Unit).HasMaxLength(50);
        b.Property(x => x.TrendDirection).HasMaxLength(20).HasDefaultValue("Flat");
        b.Property(x => x.StatusColor).HasMaxLength(20).HasDefaultValue("Green");
        b.HasIndex(x => new { x.TenantId, x.KPICode, x.SnapshotAt });
    }
}

// ── Documents ────────────────────────────────────────────────
public class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> b)
    {
        b.ToTable("Documents", "dms");
        b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(300).IsRequired();
        b.Property(x => x.Category).HasMaxLength(100).IsRequired();
        b.Property(x => x.SubCategory).HasMaxLength(100);
        b.Property(x => x.LinkedEntityType).HasMaxLength(100).IsRequired();
        b.Property(x => x.Classification).HasMaxLength(50).HasDefaultValue("Internal");
        b.Property(x => x.Tags).HasMaxLength(500);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.CurrentBlobUri).HasMaxLength(2000);
        b.Property(x => x.OriginalFileName).HasMaxLength(500);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasIndex(x => new { x.TenantId, x.LinkedEntityType, x.LinkedEntityId });
        b.Ignore(x => x.DomainEvents);
    }
}

// ── Notifications ────────────────────────────────────────────
public class NotificationEventConfiguration : IEntityTypeConfiguration<NotificationEvent>
{
    public void Configure(EntityTypeBuilder<NotificationEvent> b)
    {
        b.ToTable("NotificationEvents", "notifications");
        b.HasKey(x => x.Id);
        b.Property(x => x.EventCode).HasMaxLength(200).IsRequired();
        b.Property(x => x.EventName).HasMaxLength(200).IsRequired();
        b.Property(x => x.Module).HasMaxLength(100).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.HasIndex(x => x.EventCode).IsUnique();
    }
}

public class InAppNotificationConfiguration : IEntityTypeConfiguration<InAppNotification>
{
    public void Configure(EntityTypeBuilder<InAppNotification> b)
    {
        b.ToTable("InAppNotifications", "notifications");
        b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(300).IsRequired();
        b.Property(x => x.Body).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.ActionUrl).HasMaxLength(1000);
        b.Property(x => x.IsRead).HasDefaultValue(false);
        b.HasIndex(x => new { x.TenantId, x.RecipientUserId, x.IsRead, x.CreatedAt });
    }
}

// ── Workflow ─────────────────────────────────────────────────
public class WorkflowDefinitionConfiguration : IEntityTypeConfiguration<WorkflowDefinition>
{
    public void Configure(EntityTypeBuilder<WorkflowDefinition> b)
    {
        b.ToTable("WorkflowDefinitions", "workflow");
        b.HasKey(x => x.Id);
        b.Property(x => x.WorkflowCode).HasMaxLength(100).IsRequired();
        b.Property(x => x.WorkflowName).HasMaxLength(200).IsRequired();
        b.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.HasIndex(x => new { x.TenantId, x.WorkflowCode });
        b.Ignore(x => x.DomainEvents);
    }
}

public class WorkflowInstanceConfiguration : IEntityTypeConfiguration<WorkflowInstance>
{
    public void Configure(EntityTypeBuilder<WorkflowInstance> b)
    {
        b.ToTable("WorkflowInstances", "workflow");
        b.HasKey(x => x.Id);
        b.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
        b.Property(x => x.Status).HasMaxLength(50).HasDefaultValue("Running");
        b.Property(x => x.FinalDecision).HasMaxLength(50);
        b.HasIndex(x => new { x.TenantId, x.EntityType, x.EntityId });
        b.HasIndex(x => new { x.TenantId, x.Status });
        b.Ignore(x => x.DomainEvents);
    }
}

// ── Integration ──────────────────────────────────────────────
public class SyncLogConfiguration : IEntityTypeConfiguration<SyncLog>
{
    public void Configure(EntityTypeBuilder<SyncLog> b)
    {
        b.ToTable("SyncLogs", "integration");
        b.HasKey(x => x.Id);
        b.Property(x => x.Direction).HasMaxLength(20).IsRequired();
        b.Property(x => x.IntegrationSystem).HasMaxLength(100).IsRequired();
        b.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
        b.Property(x => x.ExternalEntityId).HasMaxLength(200);
        b.Property(x => x.InternalEntityId).HasMaxLength(200);
        b.Property(x => x.Status).HasMaxLength(50).IsRequired();
        b.Property(x => x.ErrorDetail).HasColumnType("nvarchar(max)");
        b.HasIndex(x => new { x.TenantId, x.SyncedAt });
    }
}

public class CarrierAPILogConfiguration : IEntityTypeConfiguration<CarrierAPILog>
{
    public void Configure(EntityTypeBuilder<CarrierAPILog> b)
    {
        b.ToTable("CarrierAPILogs", "integration");
        b.HasKey(x => x.Id);
        b.Property(x => x.CarrierCode).HasMaxLength(20).IsRequired();
        b.Property(x => x.OperationType).HasMaxLength(100).IsRequired();
        b.Property(x => x.RequestUrl).HasMaxLength(1000);
        b.Property(x => x.RequestPayload).HasColumnType("nvarchar(max)");
        b.Property(x => x.ResponsePayload).HasColumnType("nvarchar(max)");
        b.Property(x => x.ErrorMessage).HasMaxLength(1000);
        b.HasIndex(x => new { x.TenantId, x.CalledAt });
        b.HasIndex(x => x.ShipmentId);
    }
}

// ── Inventory (Phase 1 extensions) ──────────────────────────

public class InventoryLotConfiguration : IEntityTypeConfiguration<InventoryLot>
{
    public void Configure(EntityTypeBuilder<InventoryLot> b)
    {
        b.ToTable("InventoryLots", "inventory");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).UseIdentityColumn();
        b.Property(x => x.LotNumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.QtyReceived).HasPrecision(14, 4);
        b.Property(x => x.WeightGramsReceived).HasPrecision(14, 4);
        b.Property(x => x.WeightCaratsReceived).HasPrecision(14, 4);
        b.Property(x => x.RemainingQty).HasPrecision(14, 4);
        b.Property(x => x.RemainingWeightGrams).HasPrecision(14, 4);
        b.Property(x => x.RemainingWeightCarats).HasPrecision(14, 4);
        b.Property(x => x.UnitCost).HasPrecision(18, 4);
        b.Property(x => x.CostCurrency).HasMaxLength(3).IsRequired();
        b.Property(x => x.CostUnit).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Notes).HasMaxLength(500);
        b.HasIndex(x => new { x.TenantId, x.ItemId, x.Status });
        b.HasIndex(x => new { x.TenantId, x.LotNumber }).IsUnique();
    }
}

public class StoneLedgerEntryConfiguration : IEntityTypeConfiguration<StoneLedgerEntry>
{
    public void Configure(EntityTypeBuilder<StoneLedgerEntry> b)
    {
        b.ToTable("StoneLedger", "inventory");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).UseIdentityColumn();
        b.Property(x => x.MovementType).HasConversion<string>().HasMaxLength(30);
        b.Property(x => x.Carats).HasPrecision(14, 4);
        b.Property(x => x.Grams).HasPrecision(14, 4);
        b.Property(x => x.ReferenceType).HasMaxLength(100).IsRequired();
        b.Property(x => x.ReferenceId).HasMaxLength(100);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.HasIndex(x => new { x.TenantId, x.StoneId, x.ShapeId, x.SizeId, x.ColorId, x.ClarityId, x.EntryAt });
        b.HasIndex(x => new { x.TenantId, x.ReferenceType, x.ReferenceId });
        b.Ignore(x => x.SignedCarats);
        b.Ignore(x => x.SignedPieces);
    }
}

public class InventoryReservationConfiguration : IEntityTypeConfiguration<InventoryReservation>
{
    public void Configure(EntityTypeBuilder<InventoryReservation> b)
    {
        b.ToTable("InventoryReservations", "inventory");
        b.HasKey(x => x.Id);
        b.Property(x => x.ReservedQty).HasPrecision(14, 4);
        b.Property(x => x.ReservedWeightGrams).HasPrecision(14, 4);
        b.Property(x => x.ReservedWeightCarats).HasPrecision(14, 4);
        b.Property(x => x.ReservedPureGrams).HasPrecision(14, 4);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Notes).HasMaxLength(500);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasIndex(x => new { x.TenantId, x.SalesOrderId, x.Status });
        b.HasIndex(x => new { x.TenantId, x.ItemId, x.Status });
    }
}

// ── Procurement (Phase 1 — PR / PO / GRN) ───────────────────

public class PurchaseRequestConfiguration : IEntityTypeConfiguration<PurchaseRequest>
{
    public void Configure(EntityTypeBuilder<PurchaseRequest> b)
    {
        b.ToTable("PurchaseRequests", "procurement");
        b.HasKey(x => x.Id);
        b.Property(x => x.PRNumber).HasMaxLength(30).IsRequired();
        b.Property(x => x.Department).HasMaxLength(100).IsRequired();
        b.Property(x => x.Priority).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey("PRId").OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.TenantId, x.PRNumber }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.Status });
        b.Ignore(x => x.DomainEvents);
    }
}

public class PurchaseRequestLineConfiguration : IEntityTypeConfiguration<PurchaseRequestLine>
{
    public void Configure(EntityTypeBuilder<PurchaseRequestLine> b)
    {
        b.ToTable("PurchaseRequestLines", "procurement");
        b.HasKey(x => x.Id);
        b.Property(x => x.Description).HasMaxLength(500).IsRequired();
        b.Property(x => x.UOM).HasMaxLength(20).IsRequired();
        b.Property(x => x.RequiredQty).HasPrecision(14, 4);
        b.Property(x => x.RequiredWeightGrams).HasPrecision(14, 4);
        b.Property(x => x.RequiredWeightCarats).HasPrecision(14, 4);
        b.Property(x => x.EstimatedUnitCost).HasPrecision(18, 4);
        b.Property(x => x.CostCurrency).HasMaxLength(3);
        b.Property(x => x.Status).HasMaxLength(30);
        b.HasIndex(x => x.PRId);
    }
}

public class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> b)
    {
        b.ToTable("PurchaseOrders", "procurement");
        b.HasKey(x => x.Id);
        b.Property(x => x.PONumber).HasMaxLength(30).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        b.Property(x => x.ExchangeRate).HasPrecision(18, 6);
        b.Property(x => x.PaymentTerms).HasMaxLength(200);
        b.Property(x => x.DeliveryTerms).HasMaxLength(200);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        b.Property(x => x.TotalValue).HasPrecision(18, 4);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.Property(x => x.CostCeilingOverrideReason).HasMaxLength(1000);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasMany(x => x.Lines).WithOne().HasForeignKey("POId").OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.TenantId, x.PONumber }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.Status });
        b.Ignore(x => x.DomainEvents);
    }
}

public class PurchaseOrderLineConfiguration : IEntityTypeConfiguration<PurchaseOrderLine>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderLine> b)
    {
        b.ToTable("PurchaseOrderLines", "procurement");
        b.HasKey(x => x.Id);
        b.Property(x => x.Description).HasMaxLength(500).IsRequired();
        b.Property(x => x.UOM).HasMaxLength(20).IsRequired();
        b.Property(x => x.OrderedQty).HasPrecision(14, 4);
        b.Property(x => x.OrderedWeightGrams).HasPrecision(14, 4);
        b.Property(x => x.OrderedWeightCarats).HasPrecision(14, 4);
        b.Property(x => x.UnitCost).HasPrecision(18, 4);
        b.Property(x => x.CostUnit).HasMaxLength(20);
        b.Property(x => x.CostCurrency).HasMaxLength(3);
        b.Property(x => x.TotalCost).HasPrecision(18, 4);
        b.Property(x => x.ReceivedQty).HasPrecision(14, 4);
        b.Property(x => x.ReceivedWeightGrams).HasPrecision(14, 4);
        b.Property(x => x.AnnexureCeilingValue).HasPrecision(18, 4);
        b.Property(x => x.CeilingCurrency).HasMaxLength(3);
        b.Property(x => x.LineStatus).HasMaxLength(30);
        b.HasIndex(x => x.POId);
    }
}

public class GoodsReceiptNoteConfiguration : IEntityTypeConfiguration<GoodsReceiptNote>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptNote> b)
    {
        b.ToTable("GoodsReceiptNotes", "procurement");
        b.HasKey(x => x.Id);
        b.Property(x => x.GRNNumber).HasMaxLength(30).IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.InspectionResult).HasConversion<string>().HasMaxLength(30);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasMany(x => x.Lines).WithOne().HasForeignKey("GRNId").OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasIndex(x => new { x.TenantId, x.GRNNumber }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.POId });
        b.Ignore(x => x.DomainEvents);
    }
}

public class GRNLineConfiguration : IEntityTypeConfiguration<GRNLine>
{
    public void Configure(EntityTypeBuilder<GRNLine> b)
    {
        b.ToTable("GRNLines", "procurement");
        b.HasKey(x => x.Id);
        b.Property(x => x.ReceivedQty).HasPrecision(14, 4);
        b.Property(x => x.ReceivedWeightGrams).HasPrecision(14, 4);
        b.Property(x => x.ReceivedWeightCarats).HasPrecision(14, 4);
        b.Property(x => x.ActualUnitCost).HasPrecision(18, 4);
        b.Property(x => x.CostUnit).HasMaxLength(20);
        b.Property(x => x.CostCurrency).HasMaxLength(3);
        b.Property(x => x.AnnexureCeiling).HasPrecision(18, 4);
        b.Property(x => x.OverrideReason).HasMaxLength(1000);
        b.HasIndex(x => x.GRNId);
    }
}
