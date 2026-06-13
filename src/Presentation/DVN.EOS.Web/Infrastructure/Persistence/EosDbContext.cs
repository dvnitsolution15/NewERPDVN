using DVN.EOS.Commission.Domain;
using DVN.EOS.CustomerRelations.Domain;
using DVN.EOS.Costing.Domain;
using DVN.EOS.Commercial.Domain;
using DVN.EOS.Documents.Domain;
using DVN.EOS.Finance.Domain;
using DVN.EOS.HumanResources.Domain;
using DVN.EOS.IAM.Domain;
using DVN.EOS.Intelligence.Domain;
using DVN.EOS.Integration.Domain;
using DVN.EOS.Inventory.Domain;
using DVN.EOS.MES.Domain;
using DVN.EOS.MetalAccounting.Domain;
using DVN.EOS.Notifications.Domain;
using DVN.EOS.Platform.Domain;
using DVN.EOS.PLM.Domain;
using DVN.EOS.Procurement.Domain;
using DVN.EOS.Quality.Domain;
using DVN.EOS.Shipping.Domain;
using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Workflow.Domain;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Persistence;

public class EosDbContext(DbContextOptions<EosDbContext> options) : DbContext(options)
{
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // platform schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TenantConfiguration> TenantConfigurations => Set<TenantConfiguration>();
    public DbSet<DocumentSequence> DocumentSequences => Set<DocumentSequence>();
    public DbSet<Currency> Currencies => Set<Currency>();
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();
    public DbSet<SystemAuditEntry> SystemAuditLog => Set<SystemAuditEntry>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // iam schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<MFABackupCode> MFABackupCodes => Set<MFABackupCode>();
    public DbSet<AuthAuditEntry> AuthAuditLog => Set<AuthAuditEntry>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // masters schema (Phase 2 â€” Master Data)
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<MasterCategory> MasterCategories => Set<MasterCategory>();
    public DbSet<MasterSubcategory> MasterSubcategories => Set<MasterSubcategory>();
    public DbSet<MasterMetal> MasterMetals => Set<MasterMetal>();
    public DbSet<MasterMetalKarat> MasterMetalKarats => Set<MasterMetalKarat>();
    public DbSet<MasterMetalTone> MasterMetalTones => Set<MasterMetalTone>();
    public DbSet<MasterMetalChartValue> MasterMetalChartValues => Set<MasterMetalChartValue>();
    public DbSet<MasterDailyMetalRate> MasterDailyMetalRates => Set<MasterDailyMetalRate>();
    public DbSet<MasterMetalTaxCharge> MasterMetalTaxCharges => Set<MasterMetalTaxCharge>();
    public DbSet<MasterStone> MasterStones => Set<MasterStone>();
    public DbSet<MasterStoneShape> MasterStoneShapes => Set<MasterStoneShape>();
    public DbSet<MasterStoneSize> MasterStoneSizes => Set<MasterStoneSize>();
    public DbSet<MasterStoneColor> MasterStoneColors => Set<MasterStoneColor>();
    public DbSet<MasterStoneClarity> MasterStoneClarity => Set<MasterStoneClarity>();
    public DbSet<MasterStonePriceMaster> MasterStonePrices => Set<MasterStonePriceMaster>();
    public DbSet<MasterGrade> MasterGrades => Set<MasterGrade>();
    public DbSet<MasterWebsiteDomain> MasterWebsiteDomains => Set<MasterWebsiteDomain>();
    public DbSet<MasterStoneVendor> MasterStoneVendors => Set<MasterStoneVendor>();

    // Phase 3 â€” Pricing Engine
    public DbSet<MasterProductionProcess> MasterProductionProcesses => Set<MasterProductionProcess>();
    public DbSet<MasterProductionCombination> MasterProductionCombinations => Set<MasterProductionCombination>();
    public DbSet<MasterLabourType> MasterLabourTypes => Set<MasterLabourType>();
    public DbSet<MasterLabourRate> MasterLabourRates => Set<MasterLabourRate>();
    public DbSet<MasterSettingCharge> MasterSettingCharges => Set<MasterSettingCharge>();
    public DbSet<MasterPlatingRate> MasterPlatingRates => Set<MasterPlatingRate>();
    public DbSet<MasterPackingRate> MasterPackingRates => Set<MasterPackingRate>();
    public DbSet<MasterMarginRate> MasterMarginRates => Set<MasterMarginRate>();
    public DbSet<MasterWebPriceMaster> MasterWebPrices => Set<MasterWebPriceMaster>();
    public DbSet<MasterWebPriceStoneDetail> MasterWebPriceStoneDetails => Set<MasterWebPriceStoneDetail>();

    // Price Calculator Master
    public DbSet<PriceCalcConfig> PriceCalcConfigs => Set<PriceCalcConfig>();
    public DbSet<PriceCalcMaterial> PriceCalcMaterials => Set<PriceCalcMaterial>();
    public DbSet<PriceCalcLaborRate> PriceCalcLaborRates => Set<PriceCalcLaborRate>();
    public DbSet<StoneCalcRate> StoneCalcRates => Set<StoneCalcRate>();
    public DbSet<ChainCalcRate> ChainCalcRates => Set<ChainCalcRate>();
    public DbSet<FindingsCalcRate> FindingsCalcRates => Set<FindingsCalcRate>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // design schema (DVN Design Master)
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<DesignMaster> DesignMasters => Set<DesignMaster>();
    public DbSet<DesignReference> DesignReferences => Set<DesignReference>();
    public DbSet<DesignStone> DesignStones => Set<DesignStone>();
    public DbSet<DesignMetal> DesignMetals => Set<DesignMetal>();
    public DbSet<DesignFinding> DesignFindings => Set<DesignFinding>();
    public DbSet<DesignImage> DesignImages => Set<DesignImage>();
    public DbSet<DesignDimension> DesignDimensions => Set<DesignDimension>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // costing schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<Costing.Domain.Costing> Costings => Set<Costing.Domain.Costing>();
    public DbSet<CostingVersion> CostingVersions => Set<CostingVersion>();
    public DbSet<CostComponent> CostComponents => Set<CostComponent>();
    public DbSet<MetalRateSnapshot> MetalRateSnapshots => Set<MetalRateSnapshot>();
    public DbSet<CostingScenario> CostingScenarios => Set<CostingScenario>();
    public DbSet<MarginThreshold> MarginThresholds => Set<MarginThreshold>();
    public DbSet<DVN.EOS.Costing.Domain.PILineAnnexure> PILineAnnexures => Set<DVN.EOS.Costing.Domain.PILineAnnexure>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // commercial schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<RFQ> RFQs => Set<RFQ>();
    public DbSet<NegotiationRound> NegotiationRounds => Set<NegotiationRound>();
    public DbSet<Quotation> Quotations => Set<Quotation>();
    public DbSet<QuotationLineItem> QuotationLineItems => Set<QuotationLineItem>();
    public DbSet<ProformaInvoice> ProformaInvoices => Set<ProformaInvoice>();
    public DbSet<PILineItem> PILineItems => Set<PILineItem>();
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<OrderLineItem> OrderLineItems => Set<OrderLineItem>();
    public DbSet<OrderAmendment> OrderAmendments => Set<OrderAmendment>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // procurement schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<PurchaseRequest> PurchaseRequests => Set<PurchaseRequest>();
    public DbSet<PurchaseRequestLine> PurchaseRequestLines => Set<PurchaseRequestLine>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    public DbSet<GoodsReceiptNote> GoodsReceiptNotes => Set<GoodsReceiptNote>();
    public DbSet<GRNLine> GRNLines => Set<GRNLine>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // inventory schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<DVN.EOS.Inventory.Domain.StockBalance> StockBalances => Set<DVN.EOS.Inventory.Domain.StockBalance>();
    public DbSet<DVN.EOS.Inventory.Domain.InventoryLot> InventoryLots => Set<DVN.EOS.Inventory.Domain.InventoryLot>();
    public DbSet<DVN.EOS.Inventory.Domain.StoneLedgerEntry> StoneLedger => Set<DVN.EOS.Inventory.Domain.StoneLedgerEntry>();
    public DbSet<DVN.EOS.Inventory.Domain.InventoryReservation> InventoryReservations => Set<DVN.EOS.Inventory.Domain.InventoryReservation>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // metal schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<MetalLedger> MetalLedgers => Set<MetalLedger>();
    public DbSet<MetalLedgerEntry> MetalLedgerEntries => Set<MetalLedgerEntry>();
    public DbSet<MetalFixing> MetalFixings => Set<MetalFixing>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // mes schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<RoutingTemplate> RoutingTemplates => Set<RoutingTemplate>();
    public DbSet<RoutingStage> RoutingStages => Set<RoutingStage>();
    public DbSet<ProductionOrder> ProductionOrders => Set<ProductionOrder>();
    public DbSet<JobCard> JobCards => Set<JobCard>();
    public DbSet<JobCardEmployee> JobCardEmployees => Set<JobCardEmployee>();
    public DbSet<ProductionMedia> ProductionMedia => Set<ProductionMedia>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // quality schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<QualityInspection> QualityInspections => Set<QualityInspection>();
    public DbSet<InspectionCriterion> InspectionCriteria => Set<InspectionCriterion>();
    public DbSet<DefectFound> DefectsFound => Set<DefectFound>();
    public DbSet<DefectMaster> DefectMaster => Set<DefectMaster>();
    public DbSet<CAPA> CAPAs => Set<CAPA>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // shipping schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<Shipment> Shipments => Set<Shipment>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // crm schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Complaint> Complaints => Set<Complaint>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // finance schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<CustomerInvoice> CustomerInvoices => Set<CustomerInvoice>();
    public DbSet<DVN.EOS.Finance.Domain.GoldLoan> GoldLoans => Set<DVN.EOS.Finance.Domain.GoldLoan>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // hr schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<Employee> Employees => Set<Employee>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // commission schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<CommissionRule> CommissionRules => Set<CommissionRule>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // intelligence schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<KPISnapshot> KPISnapshots => Set<KPISnapshot>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // dms schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<Document> Documents => Set<Document>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // notifications schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<NotificationEvent> NotificationEvents => Set<NotificationEvent>();
    public DbSet<InAppNotification> InAppNotifications => Set<InAppNotification>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // workflow schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<WorkflowDefinition> WorkflowDefinitions => Set<WorkflowDefinition>();
    public DbSet<WorkflowInstance> WorkflowInstances => Set<WorkflowInstance>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // integration schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<SyncLog> SyncLogs => Set<SyncLog>();
    public DbSet<CarrierAPILog> CarrierAPILogs => Set<CarrierAPILog>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // sales schema (Phase 4 â€” DVN Sales Flow)
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<DVN.EOS.Web.Infrastructure.Sales.SalesSequence> SalesSequences => Set<DVN.EOS.Web.Infrastructure.Sales.SalesSequence>();
    public DbSet<DVN.EOS.Web.Infrastructure.Sales.SalesInquiry> SalesInquiries => Set<DVN.EOS.Web.Infrastructure.Sales.SalesInquiry>();
    public DbSet<DVN.EOS.Web.Infrastructure.Sales.SalesInquirySpec> SalesInquirySpecs => Set<DVN.EOS.Web.Infrastructure.Sales.SalesInquirySpec>();
    public DbSet<DVN.EOS.Web.Infrastructure.Sales.SalesQuotation> SalesQuotations => Set<DVN.EOS.Web.Infrastructure.Sales.SalesQuotation>();
    public DbSet<DVN.EOS.Web.Infrastructure.Sales.SalesQuotationLine> SalesQuotationLines => Set<DVN.EOS.Web.Infrastructure.Sales.SalesQuotationLine>();
    public DbSet<DVN.EOS.Web.Infrastructure.Sales.SalesProformaInvoice> SalesProformaInvoices => Set<DVN.EOS.Web.Infrastructure.Sales.SalesProformaInvoice>();
    public DbSet<DVN.EOS.Web.Infrastructure.Sales.SalesPILine> SalesPILines => Set<DVN.EOS.Web.Infrastructure.Sales.SalesPILine>();
    public DbSet<DVN.EOS.Web.Infrastructure.Sales.PIQuotation> PIQuotations => Set<DVN.EOS.Web.Infrastructure.Sales.PIQuotation>();
    public DbSet<DVN.EOS.Web.Infrastructure.Sales.DvnOrder> DvnOrders => Set<DVN.EOS.Web.Infrastructure.Sales.DvnOrder>();
    public DbSet<DVN.EOS.Web.Infrastructure.Sales.DvnOrderLine> DvnOrderLines => Set<DVN.EOS.Web.Infrastructure.Sales.DvnOrderLine>();
    public DbSet<DVN.EOS.Web.Infrastructure.Sales.SalesInquiryImage> SalesInquiryImages => Set<DVN.EOS.Web.Infrastructure.Sales.SalesInquiryImage>();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // whatsapp schema
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public DbSet<DVN.EOS.WhatsApp.Domain.WhatsAppContact> WhatsAppContacts => Set<DVN.EOS.WhatsApp.Domain.WhatsAppContact>();
    public DbSet<DVN.EOS.WhatsApp.Domain.WhatsAppConversation> WhatsAppConversations => Set<DVN.EOS.WhatsApp.Domain.WhatsAppConversation>();
    public DbSet<DVN.EOS.WhatsApp.Domain.WhatsAppMessage> WhatsAppMessages => Set<DVN.EOS.WhatsApp.Domain.WhatsAppMessage>();
    public DbSet<DVN.EOS.WhatsApp.Domain.WhatsAppTemplate> WhatsAppTemplates => Set<DVN.EOS.WhatsApp.Domain.WhatsAppTemplate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EosDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DVN.EOS.SharedKernel.Primitives.TenantId>()
            .HaveConversion<TenantIdConverter>();
        configurationBuilder.Properties<DVN.EOS.SharedKernel.Primitives.UserId>()
            .HaveConversion<UserIdConverter>();
        configurationBuilder.Properties<decimal>()
            .HavePrecision(18, 4);
    }
}

