using DVN.EOS.IAM.Domain;
using DVN.EOS.MES.Domain;
using DVN.EOS.Platform.Domain;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.Web.Infrastructure.Sales;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    private static readonly UserId SystemUser = UserId.System;

    public static async Task SeedAsync(EosDbContext db, IConfiguration config, ILogger logger)
    {
        try
        {
            logger.LogInformation("Starting database seed...");
            await db.Database.MigrateAsync();

            await SeedCurrenciesAsync(db, logger);
            var tenantId = await SeedDVNJewelryTenantAsync(db, config, logger);
            await SeedDocumentSequencesAsync(db, tenantId, logger);
            await SeedPermissionsAsync(db, logger);
            await SeedRolesAsync(db, tenantId, db, logger);
            await SeedAdminUserAsync(db, tenantId, config, logger);

            // Phase 2 — Master Data
            await MasterDataSeeder.SeedAsync(db, logger);
            await MasterDataSeeder.SeedPriceCalcAsync(db, tenantId.Value, logger);

            // Phase 4 — MES Routing Template
            await SeedDVNJewelryRoutingAsync(db, tenantId, logger);

            // Phase 4/5 — Sales Demo Data
            await SeedSalesDemoDataAsync(db, tenantId, logger);

            logger.LogInformation("Database seed completed successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database seed failed.");
            throw;
        }
    }

    private static async Task SeedCurrenciesAsync(EosDbContext db, ILogger logger)
    {
        if (await db.Currencies.AnyAsync()) return;

        var currencies = new[]
        {
            Currency.Create("USD", "US Dollar", "$", 2),
            Currency.Create("EUR", "Euro", "€", 2),
            Currency.Create("GBP", "British Pound", "£", 2),
            Currency.Create("AED", "UAE Dirham", "AED", 2),
            Currency.Create("INR", "Indian Rupee", "₹", 2),
            Currency.Create("HKD", "Hong Kong Dollar", "HK$", 2),
            Currency.Create("SGD", "Singapore Dollar", "S$", 2),
            Currency.Create("AUD", "Australian Dollar", "A$", 2),
            Currency.Create("CAD", "Canadian Dollar", "CA$", 2),
            Currency.Create("JPY", "Japanese Yen", "¥", 0),
            Currency.Create("CHF", "Swiss Franc", "CHF", 2),
            Currency.Create("CNY", "Chinese Yuan", "¥", 2),
            Currency.Create("THB", "Thai Baht", "฿", 2),
        };

        db.Currencies.AddRange(currencies);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} currencies.", currencies.Length);
    }

    private static async Task<TenantId> SeedDVNJewelryTenantAsync(EosDbContext db, IConfiguration config, ILogger logger)
    {
        var existing = await db.Tenants.FirstOrDefaultAsync(t => t.TenantCode == "DVNJEWELRY");
        if (existing is not null)
        {
            logger.LogInformation("DVNJEWELRY tenant already exists: {TenantId}", existing.Id);
            return new TenantId(existing.Id);
        }

        var tenant = Tenant.Create("DVNJEWELRY", "DVN Jewelry Pvt Ltd", "USD", "Asia/Kolkata", SystemUser);
        tenant.UpdateProfile(
            tradeName: "DVNJEWELRY",
            logoUri: null,
            addressLine1: "123 Jewelry District",
            city: "Mumbai",
            country: "India",
            phone: null,
            email: "admin@dvnjewelry.com",
            taxId: null,
            gstNumber: null,
            updatedBy: SystemUser);

        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();

        var tenantId = new TenantId(tenant.Id);
        logger.LogInformation("Seeded DVNJEWELRY tenant: {TenantId}", tenant.Id);
        return tenantId;
    }

    private static async Task SeedDocumentSequencesAsync(EosDbContext db, TenantId tenantId, ILogger logger)
    {
        if (await db.DocumentSequences.AnyAsync(s => s.TenantId == tenantId)) return;

        var sequences = new[]
        {
            DocumentSequence.Create(tenantId, SequenceCodes.RFQ, "RFQ-", null, 5),
            DocumentSequence.Create(tenantId, SequenceCodes.Quotation, "QT-", null, 5),
            DocumentSequence.Create(tenantId, SequenceCodes.ProformaInvoice, "PI-", null, 5),
            DocumentSequence.Create(tenantId, SequenceCodes.SalesOrder, "SO-", null, 5),
            DocumentSequence.Create(tenantId, SequenceCodes.ProductionOrder, "PO-", null, 5),
            DocumentSequence.Create(tenantId, SequenceCodes.PurchaseRequisition, "PR-", null, 5),
            DocumentSequence.Create(tenantId, SequenceCodes.PurchaseOrder, "POH-", null, 5),
            DocumentSequence.Create(tenantId, SequenceCodes.GoodsReceiptNote, "GRN-", null, 5),
            DocumentSequence.Create(tenantId, SequenceCodes.Shipment, "SHP-", null, 5),
            DocumentSequence.Create(tenantId, SequenceCodes.CustomerInvoice, "INV-", null, 5),
            DocumentSequence.Create(tenantId, SequenceCodes.CreditNote, "CN-", null, 5),
            DocumentSequence.Create(tenantId, SequenceCodes.Complaint, "CMP-", null, 5),
            DocumentSequence.Create(tenantId, SequenceCodes.RMA, "RMA-", null, 5),
            DocumentSequence.Create(tenantId, SequenceCodes.RepairOrder, "REP-", null, 5),
            DocumentSequence.Create(tenantId, SequenceCodes.DesignRequest, "DR-", null, 5),
            DocumentSequence.Create(tenantId, SequenceCodes.CAPA, "CAPA-", null, 4),
            DocumentSequence.Create(tenantId, SequenceCodes.PayrollRun, "PAY-", null, 4),
            DocumentSequence.Create(tenantId, "DESIGN", "DVN-", null, 5),
            DocumentSequence.Create(tenantId, "MOLD", "MLD-", null, 4),
            DocumentSequence.Create(tenantId, "CUST", "CUST-", null, 5),
            DocumentSequence.Create(tenantId, "VND", "VND-", null, 4),
            DocumentSequence.Create(tenantId, "EMP", "EMP-", null, 4),
        };

        db.DocumentSequences.AddRange(sequences);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} document sequences.", sequences.Length);
    }

    private static async Task SeedPermissionsAsync(EosDbContext db, ILogger logger)
    {
        if (await db.Permissions.AnyAsync()) return;

        var allCodes = GetAllPermissionCodes();
        var permissions = allCodes.Select(code => Permission.Create(code)).ToList();

        db.Permissions.AddRange(permissions);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} permissions.", permissions.Count);
    }

    private static async Task SeedRolesAsync(EosDbContext db, TenantId tenantId, EosDbContext dbCtx, ILogger logger)
    {
        if (await db.Roles.AnyAsync(r => r.TenantId == tenantId)) return;

        var allPermissions = await db.Permissions.ToDictionaryAsync(p => p.PermissionCode, p => p.Id);

        var roles = new List<(string Code, string Name, string[] Permissions, bool MFARequired, bool BypassDataScope)>
        {
            (RoleCodes.MD, "Managing Director",
                GetAllPermissionCodes().ToArray(), true, true),
            (RoleCodes.OpsDirector, "Operations Director",
                GetOpsDirectorPermissions(), true, false),
            (RoleCodes.FinanceDirector, "Finance Director",
                GetFinanceDirectorPermissions(), true, false),
            (RoleCodes.SalesManager, "Sales Manager",
                GetSalesManagerPermissions(), false, false),
            (RoleCodes.ProductionManager, "Production Manager",
                GetProductionManagerPermissions(), false, false),
            (RoleCodes.QCManager, "QC Manager",
                GetQCManagerPermissions(), false, false),
            (RoleCodes.DesignManager, "Design Manager",
                GetDesignManagerPermissions(), false, false),
            (RoleCodes.ProcurementManager, "Procurement Manager",
                GetProcurementManagerPermissions(), false, false),
            (RoleCodes.InventoryManager, "Inventory Manager",
                GetInventoryManagerPermissions(), false, false),
            (RoleCodes.HRManager, "HR Manager",
                GetHRManagerPermissions(), false, false),
            (RoleCodes.ITAdmin, "IT Administrator",
                GetITAdminPermissions(), true, false),
            (RoleCodes.Salesperson, "Salesperson",
                GetSalespersonPermissions(), false, false),
            (RoleCodes.CostingExecutive, "Costing Executive",
                GetCostingExecPermissions(), false, false),
            (RoleCodes.Designer, "Designer",
                GetDesignerPermissions(), false, false),
            (RoleCodes.ProductionSupervisor, "Production Supervisor",
                GetProductionSupervisorPermissions(), false, false),
            (RoleCodes.ProductionWorker, "Production Worker",
                GetProductionWorkerPermissions(), false, false),
            (RoleCodes.QCInspector, "QC Inspector",
                GetQCInspectorPermissions(), false, false),
            (RoleCodes.StoreKeeper, "Store Keeper",
                GetStoreKeeperPermissions(), false, false),
            (RoleCodes.AccountsExecutive, "Accounts Executive",
                GetAccountsExecPermissions(), false, false),
            (RoleCodes.HRExecutive, "HR Executive",
                GetHRExecPermissions(), false, false),
            (RoleCodes.DispatchExecutive, "Dispatch Executive",
                GetDispatchExecPermissions(), false, false),
            (RoleCodes.CustomerPortal, "Customer Portal User",
                GetPortalPermissions(), false, false),
            (RoleCodes.Auditor, "Internal Auditor",
                GetAuditorPermissions(), false, false),
        };

        foreach (var (code, name, permCodes, mfaRequired, bypassScope) in roles)
        {
            var role = Role.Create(tenantId, code, name, null, mfaRequired, bypassScope, true, SystemUser);
            foreach (var permCode in permCodes)
            {
                if (allPermissions.TryGetValue(permCode, out var permId))
                    role.GrantPermission(permId, SystemUser);
            }
            db.Roles.Add(role);
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} roles.", roles.Count);
    }

    private static async Task SeedAdminUserAsync(EosDbContext db, TenantId tenantId, IConfiguration config, ILogger logger)
    {
        var adminEmail = config["Seed:AdminEmail"] ?? "admin@dvnjewelry.com";
        if (await db.Users.AnyAsync(u => u.NormalizedEmail == adminEmail.ToUpperInvariant()))
        {
            logger.LogInformation("Admin user already exists.");
            return;
        }

        var adminPassword = config["Seed:AdminPassword"] ?? "Admin@DVN2025!";
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword, workFactor: 12);

        var adminUser = User.Create(tenantId, adminEmail, passwordHash, "System Administrator", "IT", SystemUser);
        adminUser.Activate(SystemUser);

        // Assign MD role
        var mdRole = await db.Roles.FirstOrDefaultAsync(r => r.TenantId == tenantId && r.RoleCode == RoleCodes.MD);
        if (mdRole is not null) adminUser.AssignRole(mdRole.Id, SystemUser);

        db.Users.Add(adminUser);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded admin user: {Email}", adminEmail);
    }

    // ── Permission helper methods ─────────────────────────────

    private static IEnumerable<string> GetAllPermissionCodes() =>
        typeof(PermissionCodes).GetNestedTypes()
            .SelectMany(t => t.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                .Where(f => f.IsLiteral)
                .Select(f => (string)f.GetValue(null)!));

    private static string[] GetOpsDirectorPermissions() => new[]
    {
        PermissionCodes.PLM.DesignRequestsView, PermissionCodes.PLM.DesignRequestsAssign,
        PermissionCodes.PLM.DesignsView, PermissionCodes.PLM.BOMView, PermissionCodes.PLM.MoldsView,
        PermissionCodes.Commercial.RFQView, PermissionCodes.Commercial.OrdersView,
        PermissionCodes.Commercial.OrdersConfirm, PermissionCodes.Commercial.OrdersCancel,
        PermissionCodes.Commercial.OrdersApproveAmendment, PermissionCodes.Commercial.OrdersProfitabilityView,
        PermissionCodes.MES.OrdersView, PermissionCodes.MES.OrdersCreate, PermissionCodes.MES.OrdersSchedule,
        PermissionCodes.MES.OrdersHold, PermissionCodes.MES.OrdersCancel, PermissionCodes.MES.JobCardsView,
        PermissionCodes.MES.JobCardsStart, PermissionCodes.MES.JobCardsComplete,
        PermissionCodes.MES.RoutingsView, PermissionCodes.MES.RoutingsConfigure,
        PermissionCodes.MES.WorkstationsView, PermissionCodes.MES.WorkstationsConfigure,
        PermissionCodes.MES.MachinesView, PermissionCodes.MES.MachinesConfigure,
        PermissionCodes.MES.AnalyticsView, PermissionCodes.MES.MediaView,
        PermissionCodes.Metal.LedgerView, PermissionCodes.Metal.BalanceView, PermissionCodes.Metal.ReportsView,
        PermissionCodes.Inventory.ItemsView, PermissionCodes.Inventory.LedgerView,
        PermissionCodes.Quality.IQCView, PermissionCodes.Quality.ProcessQCView,
        PermissionCodes.Quality.FinalQCView, PermissionCodes.Quality.CAPAView, PermissionCodes.Quality.AnalyticsView,
        PermissionCodes.Shipping.ShipmentsView, PermissionCodes.Shipping.DocumentsView,
        PermissionCodes.Shipping.TrackingView, PermissionCodes.Intelligence.KPIView,
        PermissionCodes.Intelligence.AnalyticsView,
    };

    private static string[] GetFinanceDirectorPermissions() => new[]
    {
        PermissionCodes.Costing.CostingsView, PermissionCodes.Costing.CostingsApprove,
        PermissionCodes.Costing.CostingsReject, PermissionCodes.Costing.CostingsExport,
        PermissionCodes.Costing.RatesView, PermissionCodes.Costing.RatesOverride,
        PermissionCodes.Costing.LaborRatesConfigure, PermissionCodes.Costing.MachineRatesConfigure,
        PermissionCodes.Costing.OverheadConfigure, PermissionCodes.Costing.MarginsConfigure,
        PermissionCodes.Commercial.OrdersProfitabilityView, PermissionCodes.Commercial.OrdersView,
        PermissionCodes.Finance.InvoicesView, PermissionCodes.Finance.InvoicesCreate,
        PermissionCodes.Finance.InvoicesApprove, PermissionCodes.Finance.InvoicesReverse,
        PermissionCodes.Finance.PaymentsView, PermissionCodes.Finance.PaymentsRecord,
        PermissionCodes.Finance.ARView, PermissionCodes.Finance.ARExport,
        PermissionCodes.Finance.APView, PermissionCodes.Finance.APRecord,
        PermissionCodes.Finance.APApprove, PermissionCodes.Finance.APPaymentRun,
        PermissionCodes.Finance.ReportsView, PermissionCodes.Finance.ReportsExport,
        PermissionCodes.Finance.GoldLoansView, PermissionCodes.Finance.GoldLoansManage,
        PermissionCodes.Metal.LedgerView, PermissionCodes.Metal.LedgerAdjust,
        PermissionCodes.Metal.LedgerReceipt, PermissionCodes.Metal.BalanceView,
        PermissionCodes.Metal.FixingView, PermissionCodes.Metal.FixingRecord,
        PermissionCodes.Metal.LossAuthorize, PermissionCodes.Metal.ReportsView,
        PermissionCodes.Intelligence.DashboardView, PermissionCodes.Intelligence.KPIView,
        PermissionCodes.Intelligence.AnalyticsView,
    };

    private static string[] GetSalesManagerPermissions() => new[]
    {
        PermissionCodes.Commercial.RFQView, PermissionCodes.Commercial.RFQCreate,
        PermissionCodes.Commercial.RFQAssign, PermissionCodes.Commercial.RFQApprove,
        PermissionCodes.Commercial.RFQMarkWon, PermissionCodes.Commercial.RFQMarkLost,
        PermissionCodes.Commercial.RFQExport, PermissionCodes.Commercial.QuotationsView,
        PermissionCodes.Commercial.QuotationsGenerate, PermissionCodes.Commercial.QuotationsSend,
        PermissionCodes.Commercial.PIView, PermissionCodes.Commercial.PIGenerate,
        PermissionCodes.Commercial.PISend, PermissionCodes.Commercial.OrdersView,
        PermissionCodes.Commercial.OrdersConfirm, PermissionCodes.Commercial.OrdersAmend,
        PermissionCodes.Commercial.OrdersExport, PermissionCodes.Commercial.AnalyticsView,
        PermissionCodes.PLM.DesignsView, PermissionCodes.PLM.BOMView,
        PermissionCodes.Costing.CostingsView, PermissionCodes.Costing.CostingsCreate,
        PermissionCodes.Costing.CostingsEdit, PermissionCodes.Costing.RatesView,
        PermissionCodes.CRM.CustomersView, PermissionCodes.CRM.CustomersCreate,
        PermissionCodes.CRM.CustomersEdit, PermissionCodes.Intelligence.KPIView,
    };

    private static string[] GetProductionManagerPermissions() => new[]
    {
        PermissionCodes.MES.OrdersView, PermissionCodes.MES.OrdersCreate,
        PermissionCodes.MES.OrdersSchedule, PermissionCodes.MES.OrdersHold,
        PermissionCodes.MES.OrdersCancel, PermissionCodes.MES.OrdersExport,
        PermissionCodes.MES.JobCardsView, PermissionCodes.MES.JobCardsStart,
        PermissionCodes.MES.JobCardsComplete, PermissionCodes.MES.JobCardsIssueMaterial,
        PermissionCodes.MES.JobCardsReturnMaterial, PermissionCodes.MES.JobCardsUploadMedia,
        PermissionCodes.MES.JobCardsRecordRework, PermissionCodes.MES.RoutingsView,
        PermissionCodes.MES.RoutingsConfigure, PermissionCodes.MES.WorkstationsView,
        PermissionCodes.MES.WorkstationsConfigure, PermissionCodes.MES.MachinesView,
        PermissionCodes.MES.MachinesConfigure, PermissionCodes.MES.AnalyticsView,
        PermissionCodes.MES.MediaView, PermissionCodes.Metal.LedgerView,
        PermissionCodes.Metal.BalanceView, PermissionCodes.Metal.RecoveryRecord,
        PermissionCodes.PLM.MoldsView, PermissionCodes.PLM.MoldsMaintenance,
        PermissionCodes.Inventory.ItemsView, PermissionCodes.Inventory.LedgerView,
        PermissionCodes.Quality.ProcessQCView, PermissionCodes.Quality.FinalQCView,
    };

    private static string[] GetQCManagerPermissions() => new[]
    {
        PermissionCodes.Quality.IQCView, PermissionCodes.Quality.IQCPerform,
        PermissionCodes.Quality.ProcessQCView, PermissionCodes.Quality.ProcessQCPerform,
        PermissionCodes.Quality.FinalQCView, PermissionCodes.Quality.FinalQCPerform,
        PermissionCodes.Quality.FinalQCCertificate, PermissionCodes.Quality.DefectsView,
        PermissionCodes.Quality.DefectsConfigure, PermissionCodes.Quality.CAPAView,
        PermissionCodes.Quality.CAPACreate, PermissionCodes.Quality.CAPAUpdate,
        PermissionCodes.Quality.CAPAClose, PermissionCodes.Quality.AnalyticsView,
        PermissionCodes.Quality.Export, PermissionCodes.MES.MediaView,
    };

    private static string[] GetDesignManagerPermissions() => new[]
    {
        PermissionCodes.PLM.DesignRequestsView, PermissionCodes.PLM.DesignRequestsCreate,
        PermissionCodes.PLM.DesignRequestsAssign, PermissionCodes.PLM.DesignRequestsApprove,
        PermissionCodes.PLM.DesignRequestsReject, PermissionCodes.PLM.DesignsView,
        PermissionCodes.PLM.DesignsCreate, PermissionCodes.PLM.DesignsEdit,
        PermissionCodes.PLM.DesignsApprove, PermissionCodes.PLM.DesignsRetire,
        PermissionCodes.PLM.DesignsExport, PermissionCodes.PLM.BOMView, PermissionCodes.PLM.BOMEdit,
        PermissionCodes.PLM.CADFilesView, PermissionCodes.PLM.CADFilesDownload,
        PermissionCodes.PLM.CADFilesUpload, PermissionCodes.PLM.MoldsView,
        PermissionCodes.PLM.MoldsCreate, PermissionCodes.PLM.MoldsEdit,
        PermissionCodes.PLM.MoldsRetire, PermissionCodes.PLM.MoldsMaintenance,
        PermissionCodes.PLM.CollectionsView, PermissionCodes.PLM.CollectionsManage,
    };

    private static string[] GetProcurementManagerPermissions() => new[]
    {
        PermissionCodes.Inventory.ItemsView, PermissionCodes.Inventory.LedgerView,
        PermissionCodes.Inventory.AlertsView,
    };

    private static string[] GetInventoryManagerPermissions() => new[]
    {
        PermissionCodes.Inventory.ItemsView, PermissionCodes.Inventory.ItemsCreate,
        PermissionCodes.Inventory.ItemsEdit, PermissionCodes.Inventory.LedgerView,
        PermissionCodes.Inventory.LedgerAdjust, PermissionCodes.Inventory.LedgerTransfer,
        PermissionCodes.Inventory.StockCountView, PermissionCodes.Inventory.StockCountCreate,
        PermissionCodes.Inventory.StockCountApprove, PermissionCodes.Inventory.LocationsConfigure,
        PermissionCodes.Inventory.AlertsView, PermissionCodes.Inventory.Export,
        PermissionCodes.Metal.LedgerView, PermissionCodes.Metal.BalanceView,
        PermissionCodes.Metal.LedgerReceipt, PermissionCodes.Metal.RecoveryRecord,
    };

    private static string[] GetHRManagerPermissions() => new[]
    {
        PermissionCodes.HR.EmployeesView, PermissionCodes.HR.EmployeesCreate,
        PermissionCodes.HR.EmployeesEdit, PermissionCodes.HR.EmployeesTerminate,
        PermissionCodes.HR.SalaryView, PermissionCodes.HR.SalaryRevise,
        PermissionCodes.HR.PromotionsView, PermissionCodes.HR.PromotionsRecord,
        PermissionCodes.HR.SkillsView, PermissionCodes.HR.SkillsCertify,
        PermissionCodes.HR.AttendanceView, PermissionCodes.HR.AttendanceMark,
        PermissionCodes.HR.AttendanceApprove, PermissionCodes.HR.LeaveView,
        PermissionCodes.HR.LeaveApply, PermissionCodes.HR.LeaveApprove,
        PermissionCodes.HR.LeaveConfigure, PermissionCodes.HR.PayrollView,
        PermissionCodes.HR.PayrollRun, PermissionCodes.HR.PayrollFinalize,
        PermissionCodes.HR.PayrollExport, PermissionCodes.HR.TrainingView,
        PermissionCodes.HR.TrainingRecord, PermissionCodes.HR.ReportsView,
    };

    private static string[] GetITAdminPermissions() => new[]
    {
        PermissionCodes.IAM.UsersView, PermissionCodes.IAM.UsersCreate,
        PermissionCodes.IAM.UsersEdit, PermissionCodes.IAM.UsersDeactivate,
        PermissionCodes.IAM.UsersAdmin, PermissionCodes.IAM.RolesView,
        PermissionCodes.IAM.RolesCreate, PermissionCodes.IAM.RolesEdit,
        PermissionCodes.IAM.RolesDelete, PermissionCodes.IAM.PermissionsView,
        PermissionCodes.IAM.SessionsView, PermissionCodes.IAM.SessionsTerminate,
        PermissionCodes.IAM.AuditLogView, PermissionCodes.IAM.MFAConfigure,
    };

    private static string[] GetSalespersonPermissions() => new[]
    {
        PermissionCodes.Commercial.RFQView, PermissionCodes.Commercial.RFQCreate,
        PermissionCodes.Commercial.RFQMarkWon, PermissionCodes.Commercial.RFQMarkLost,
        PermissionCodes.Commercial.QuotationsView, PermissionCodes.Commercial.QuotationsGenerate,
        PermissionCodes.Commercial.QuotationsSend, PermissionCodes.Commercial.PIView,
        PermissionCodes.Commercial.PIGenerate, PermissionCodes.Commercial.PISend,
        PermissionCodes.Commercial.OrdersView, PermissionCodes.Commercial.OrdersAmend,
        PermissionCodes.PLM.DesignsView, PermissionCodes.PLM.BOMView,
        PermissionCodes.CRM.CustomersView, PermissionCodes.CRM.CustomersEdit,
        PermissionCodes.CRM.CommunicationsView, PermissionCodes.CRM.CommunicationsCreate,
        PermissionCodes.CRM.ComplaintsView,
    };

    private static string[] GetCostingExecPermissions() => new[]
    {
        PermissionCodes.Costing.CostingsView, PermissionCodes.Costing.CostingsCreate,
        PermissionCodes.Costing.CostingsEdit, PermissionCodes.Costing.RatesView,
        PermissionCodes.Costing.ScenariosCreate,
    };

    private static string[] GetDesignerPermissions() => new[]
    {
        PermissionCodes.PLM.DesignRequestsView, PermissionCodes.PLM.DesignRequestsCreate,
        PermissionCodes.PLM.DesignsView, PermissionCodes.PLM.DesignsCreate,
        PermissionCodes.PLM.DesignsEdit, PermissionCodes.PLM.BOMView,
        PermissionCodes.PLM.BOMEdit, PermissionCodes.PLM.CADFilesView,
        PermissionCodes.PLM.CADFilesDownload, PermissionCodes.PLM.CADFilesUpload,
        PermissionCodes.PLM.CollectionsView,
    };

    private static string[] GetProductionSupervisorPermissions() => new[]
    {
        PermissionCodes.MES.OrdersView, PermissionCodes.MES.OrdersHold,
        PermissionCodes.MES.JobCardsView, PermissionCodes.MES.JobCardsStart,
        PermissionCodes.MES.JobCardsComplete, PermissionCodes.MES.JobCardsIssueMaterial,
        PermissionCodes.MES.JobCardsReturnMaterial, PermissionCodes.MES.JobCardsUploadMedia,
        PermissionCodes.MES.JobCardsRecordRework, PermissionCodes.MES.WorkstationsView,
        PermissionCodes.MES.MachinesView, PermissionCodes.MES.MediaView,
        PermissionCodes.Inventory.LedgerView,
    };

    private static string[] GetProductionWorkerPermissions() => new[]
    {
        PermissionCodes.MES.JobCardsView, PermissionCodes.MES.JobCardsUploadMedia,
        PermissionCodes.MES.JobCardsRecordRework, PermissionCodes.MES.MediaView,
    };

    private static string[] GetQCInspectorPermissions() => new[]
    {
        PermissionCodes.Quality.IQCView, PermissionCodes.Quality.IQCPerform,
        PermissionCodes.Quality.ProcessQCView, PermissionCodes.Quality.ProcessQCPerform,
        PermissionCodes.Quality.FinalQCView, PermissionCodes.Quality.FinalQCPerform,
        PermissionCodes.Quality.DefectsView, PermissionCodes.Quality.CAPAView,
        PermissionCodes.Quality.CAPACreate, PermissionCodes.Quality.CAPAUpdate,
        PermissionCodes.MES.MediaView,
    };

    private static string[] GetStoreKeeperPermissions() => new[]
    {
        PermissionCodes.Inventory.ItemsView, PermissionCodes.Inventory.LedgerView,
        PermissionCodes.Inventory.LedgerTransfer, PermissionCodes.Inventory.StockCountView,
        PermissionCodes.Inventory.StockCountCreate, PermissionCodes.Inventory.AlertsView,
        PermissionCodes.Metal.LedgerView, PermissionCodes.Metal.BalanceView,
        PermissionCodes.Metal.LedgerReceipt, PermissionCodes.Metal.RecoveryRecord,
    };

    private static string[] GetAccountsExecPermissions() => new[]
    {
        PermissionCodes.Finance.InvoicesView, PermissionCodes.Finance.InvoicesCreate,
        PermissionCodes.Finance.PaymentsView, PermissionCodes.Finance.PaymentsRecord,
        PermissionCodes.Finance.ARView, PermissionCodes.Finance.APView,
        PermissionCodes.Finance.APRecord, PermissionCodes.Finance.ReportsView,
    };

    private static string[] GetHRExecPermissions() => new[]
    {
        PermissionCodes.HR.EmployeesView, PermissionCodes.HR.EmployeesCreate,
        PermissionCodes.HR.EmployeesEdit, PermissionCodes.HR.AttendanceView,
        PermissionCodes.HR.AttendanceMark, PermissionCodes.HR.LeaveView,
        PermissionCodes.HR.LeaveApply, PermissionCodes.HR.TrainingView,
        PermissionCodes.HR.TrainingRecord,
    };

    private static string[] GetDispatchExecPermissions() => new[]
    {
        PermissionCodes.Shipping.ShipmentsView, PermissionCodes.Shipping.ShipmentsCreate,
        PermissionCodes.Shipping.ShipmentsBook, PermissionCodes.Shipping.DocumentsGenerate,
        PermissionCodes.Shipping.DocumentsView, PermissionCodes.Shipping.TrackingView,
        PermissionCodes.Shipping.TrackingUpdate, PermissionCodes.Shipping.CustomsView,
        PermissionCodes.Commercial.OrdersView,
    };

    private static string[] GetPortalPermissions() => new[]
    {
        PermissionCodes.Portal.RFQView, PermissionCodes.Portal.RFQSubmit,
        PermissionCodes.Portal.QuotationsView, PermissionCodes.Portal.QuotationsAccept,
        PermissionCodes.Portal.OrdersView, PermissionCodes.Portal.OrdersConfirm,
        PermissionCodes.Portal.ShipmentsView, PermissionCodes.Portal.InvoicesView,
        PermissionCodes.Portal.DocumentsView, PermissionCodes.Portal.QCCertificatesView,
        PermissionCodes.Portal.WarrantyView, PermissionCodes.Portal.ComplaintsView,
        PermissionCodes.Portal.ComplaintsSubmit, PermissionCodes.Portal.DesignsView,
    };

    private static string[] GetAuditorPermissions() => GetAllPermissionCodes()
        .Where(p => p.EndsWith(".view") || p.EndsWith(".export"))
        .ToArray();

    // ── DVN Jewelry Production Routing ───────────────────────────────────────
    private static async Task SeedDVNJewelryRoutingAsync(EosDbContext db, TenantId tenantId, ILogger logger)
    {
        if (await db.RoutingTemplates.AnyAsync(r => r.TenantId == tenantId)) return;

        var routing = RoutingTemplate.Create(tenantId, "RT-DVN-STD-001",
            "DVN Standard Jewelry Routing", "General", SystemUser);

        var stages = new[]
        {
            ("S01", "Design Review",       1,  "Design",      30,  false, true,  false),
            ("S02", "Wax Carving / CAD",   2,  "CAD",        120,  false, true,  true),
            ("S03", "Wax Tree Assembly",   3,  "Casting",     60,  false, true,  false),
            ("S04", "Investment Casting",  4,  "Casting",    180,  false, true,  false),
            ("S05", "Quench & Pickle",     5,  "Finishing",   45,  false, true,  false),
            ("S06", "Filing & Grinding",   6,  "Finishing",  120,  false, true,  false),
            ("S07", "Stone Setting",       7,  "Setting",    180,  false, false, false),
            ("S08", "Pre-Polish QC",       8,  "QC",          30,  true,  true,  false),
            ("S09", "Polishing",           9,  "Finishing",   90,  false, true,  false),
            ("S10", "Rhodium / Plating",  10,  "Finishing",   60,  false, false, false),
            ("S11", "Final QC",           11,  "QC",          45,  true,  true,  false),
            ("S12", "Packing",            12,  "Dispatch",    30,  false, true,  false),
        };

        foreach (var (code, name, seq, wc, stdMin, isQC, mandatory, moldShot) in stages)
            routing.AddStage(code, name, seq, wc, stdMin, isQC, mandatory, moldShot);

        db.RoutingTemplates.Add(routing);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded DVN Standard Jewelry Routing template with 12 stages.");
    }

    private static async Task SeedSalesDemoDataAsync(EosDbContext db, TenantId tenantId, ILogger logger)
    {
        if (await db.SalesInquiries.AnyAsync(i => i.TenantId == tenantId.Value)) return;

        var adminId = await db.Users
            .Where(u => u.TenantId == tenantId && u.Email == "admin@dvnjewelry.com")
            .Select(u => (Guid?)u.Id)
            .FirstOrDefaultAsync();
        var userId = adminId ?? Guid.Empty;

        // Bump sequences so numbers stay clean
        var seqs = await db.SalesSequences.ToListAsync();
        var inqSeq = seqs.First(s => s.SequenceCode == "INQUIRY");
        var qtSeq  = seqs.First(s => s.SequenceCode == "QUOTATION");
        var piSeq  = seqs.First(s => s.SequenceCode == "PROFORMA");
        var ordSeq = seqs.First(s => s.SequenceCode == "ORDER");

        // ── INQUIRY 1: Ahmed Al Mansouri, Dubai ─────────────────
        inqSeq.LastNumber++;
        var inq1 = new DVN.EOS.Web.Infrastructure.Sales.SalesInquiry
        {
            InquiryNo  = $"{inqSeq.Prefix}{inqSeq.LastNumber.ToString().PadLeft(inqSeq.PadLength,'0')}",
            TenantId   = tenantId.Value,
            CustomerName    = "Ahmed Al Mansouri",
            CustomerCompany = "Al Mansouri Jewellers LLC",
            CustomerEmail   = "ahmed@almansouri.ae",
            CustomerPhone   = "+971-50-3421987",
            Source     = "WhatsApp",
            DomainId   = 1,
            Status     = "Won",
            RequiredByDate = DateOnly.FromDateTime(DateTime.Today.AddDays(45)),
            Notes      = "Customer wants classic ring styles, prefer hallmarked 18K gold. Confirmed WhatsApp order.",
            CreatedAt  = DateTimeOffset.UtcNow.AddDays(-12),
            CreatedBy  = userId
        };
        inq1.Specs.Add(new DVN.EOS.Web.Infrastructure.Sales.SalesInquirySpec
        {
            DesignSKU = "", DesignTitle = "Classic Solitaire Ring",
            CategoryName = "Ring", MetalName = "Gold", KaratName = "18K", ToneName = "Yellow",
            Size = "16", Quantity = 60, Unit = "Pcs", TotalPcs = 60,
            TargetPricePerPcUSD = 85.00m, Sequence = 1,
            SpecNotes = "Plain band with 4-prong solitaire setting"
        });
        inq1.Specs.Add(new DVN.EOS.Web.Infrastructure.Sales.SalesInquirySpec
        {
            DesignSKU = "", DesignTitle = "Byzantine Chain Bracelet",
            CategoryName = "Bracelet", MetalName = "Gold", KaratName = "18K", ToneName = "Yellow",
            Size = "19cm", Quantity = 40, Unit = "Pcs", TotalPcs = 40,
            TargetPricePerPcUSD = 120.00m, Sequence = 2,
            SpecNotes = "8mm Byzantine link, lobster clasp"
        });
        db.SalesInquiries.Add(inq1);
        await db.SaveChangesAsync();

        // Quotation for INQ-1
        qtSeq.LastNumber++;
        var qt1 = new DVN.EOS.Web.Infrastructure.Sales.SalesQuotation
        {
            QuotationNo = $"{qtSeq.Prefix}{qtSeq.LastNumber.ToString().PadLeft(qtSeq.PadLength,'0')}",
            TenantId    = tenantId.Value,
            InquiryId   = inq1.InquiryId,
            CustomerName = inq1.CustomerName,
            CustomerEmail = inq1.CustomerEmail,
            DomainId    = 1, GradeId = 2,
            QuotationDate  = DateOnly.FromDateTime(DateTime.Today.AddDays(-10)),
            ValidUntilDate = DateOnly.FromDateTime(DateTime.Today.AddDays(20)),
            Currency = "USD", ExchangeRateINR = 84.50m,
            SubTotalUSD = 9900.00m, SubTotalINR = 836550.00m,
            DiscountPct = 5m,
            TotalValueUSD = 9405.00m, TotalValueINR = 794722.50m,
            PaymentTerms = "50% Advance, 50% Before Dispatch",
            DeliveryTerms = "Ex-Works Mumbai",
            Remarks = "Prices valid for 30 days. Subject to gold rate fluctuation.",
            Status = "Accepted",
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-10),
            CreatedBy = userId,
            SentAt = DateTimeOffset.UtcNow.AddDays(-10)
        };
        qt1.Lines.Add(new DVN.EOS.Web.Infrastructure.Sales.SalesQuotationLine
        {
            DesignSKU = "", Description = "Classic Solitaire Ring 18K Yellow Gold",
            MetalSpec = "18K Yellow Gold", Size = "16",
            Quantity = 60, Unit = "Pcs", TotalPcs = 60,
            NetWeightGrams = 3.5m, TotalWeightGrams = 210m,
            UnitPriceUSD = 95.00m, UnitPriceINR = 8027.50m,
            TotalPriceUSD = 5700.00m, TotalPriceINR = 481650.00m,
            GradeId = 2, Sequence = 1
        });
        qt1.Lines.Add(new DVN.EOS.Web.Infrastructure.Sales.SalesQuotationLine
        {
            DesignSKU = "", Description = "Byzantine Chain Bracelet 18K Yellow Gold",
            MetalSpec = "18K Yellow Gold", Size = "19cm",
            Quantity = 40, Unit = "Pcs", TotalPcs = 40,
            NetWeightGrams = 6.8m, TotalWeightGrams = 272m,
            UnitPriceUSD = 105.00m, UnitPriceINR = 8872.50m,
            TotalPriceUSD = 4200.00m, TotalPriceINR = 354900.00m,
            GradeId = 2, Sequence = 2
        });
        db.SalesQuotations.Add(qt1);
        await db.SaveChangesAsync();

        // Proforma Invoice for QT-1
        piSeq.LastNumber++;
        var pi1 = new DVN.EOS.Web.Infrastructure.Sales.SalesProformaInvoice
        {
            PINo = $"{piSeq.Prefix}{piSeq.LastNumber.ToString().PadLeft(piSeq.PadLength,'0')}",
            TenantId = tenantId.Value,
            CustomerName = inq1.CustomerName,
            CustomerAddress = "Al Fahidi St, Bur Dubai",
            CustomerCity = "Dubai", CustomerCountry = "UAE",
            DomainId = 1,
            PIDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-8)),
            ExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddDays(22)),
            ExpectedDeliveryDate = DateOnly.FromDateTime(DateTime.Today.AddDays(40)),
            Currency = "USD", ExchangeRateINR = 84.50m,
            SubTotalUSD = 9405.00m,
            ShippingChargesUSD = 150.00m,
            OtherChargesUSD = 0m,
            TotalPayableUSD = 9555.00m,
            AdvanceRequiredPct = 50m,
            AdvanceAmountUSD = 4777.50m,
            BalanceDueUSD = 4777.50m,
            PaymentTerms = "50% Advance TT, 50% Before Dispatch",
            ShippingTerms = "DHL Express",
            PortOfLoading = "Mumbai", PortOfDischarge = "Dubai",
            Status = "Accepted",
            Notes = "All items to be hallmarked BIS 18K. Certificate of authenticity included.",
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-8),
            CreatedBy = userId
        };
        pi1.Lines.Add(new DVN.EOS.Web.Infrastructure.Sales.SalesPILine
        {
            DesignSKU = "", Description = "Classic Solitaire Ring 18K Yellow Gold",
            MetalSpec = "18K Yellow Gold", Size = "16",
            Quantity = 60, Unit = "Pcs", TotalPcs = 60,
            NetWeightGrams = 3.5m, PackingWeightGrams = 0.2m,
            UnitPriceUSD = 95.00m, TotalPriceUSD = 5700.00m,
            HSCode = "7113199000", Sequence = 1
        });
        pi1.Lines.Add(new DVN.EOS.Web.Infrastructure.Sales.SalesPILine
        {
            DesignSKU = "", Description = "Byzantine Chain Bracelet 18K Yellow Gold",
            MetalSpec = "18K Yellow Gold", Size = "19cm",
            Quantity = 40, Unit = "Pcs", TotalPcs = 40,
            NetWeightGrams = 6.8m, PackingWeightGrams = 0.3m,
            UnitPriceUSD = 92.625m, TotalPriceUSD = 3705.00m,
            HSCode = "7113199000", Sequence = 2
        });
        pi1.Quotations.Add(new DVN.EOS.Web.Infrastructure.Sales.PIQuotation { QuotationId = qt1.QuotationId });
        db.SalesProformaInvoices.Add(pi1);
        await db.SaveChangesAsync();

        // DVN Sales Order for PI-1
        ordSeq.LastNumber++;
        var ord1 = new DVN.EOS.Web.Infrastructure.Sales.DvnOrder
        {
            OrderNo = $"{ordSeq.Prefix}{ordSeq.LastNumber.ToString().PadLeft(ordSeq.PadLength,'0')}",
            TenantId = tenantId.Value,
            PIId = pi1.PIId,
            CustomerName = inq1.CustomerName,
            DomainId = 1,
            OrderDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-6)),
            RequiredDeliveryDate = DateOnly.FromDateTime(DateTime.Today.AddDays(40)),
            ConfirmedDeliveryDate = DateOnly.FromDateTime(DateTime.Today.AddDays(42)),
            Currency = "USD", ExchangeRateINR = 84.50m,
            TotalValueUSD = 9555.00m,
            AdvancePaidUSD = 4777.50m,
            BalanceDueUSD = 4777.50m,
            Status = "Confirmed",
            SpecialInstructions = "Hallmark BIS 18K on all pieces. Include Certificate of Authenticity.",
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-6),
            CreatedBy = userId
        };
        ord1.Lines.Add(new DVN.EOS.Web.Infrastructure.Sales.DvnOrderLine
        {
            DesignSKU = "", Description = "Classic Solitaire Ring 18K Yellow Gold",
            MetalSpec = "18K Yellow Gold", Size = "16",
            Quantity = 60, Unit = "Pcs", TotalPcs = 60,
            NetWeightGrams = 3.5m, PackingWeightGrams = 0.2m,
            UnitPriceUSD = 95.00m, TotalPriceUSD = 5700.00m,
            ProductionStatus = "InProduction", Sequence = 1
        });
        ord1.Lines.Add(new DVN.EOS.Web.Infrastructure.Sales.DvnOrderLine
        {
            DesignSKU = "", Description = "Byzantine Chain Bracelet 18K Yellow Gold",
            MetalSpec = "18K Yellow Gold", Size = "19cm",
            Quantity = 40, Unit = "Pcs", TotalPcs = 40,
            NetWeightGrams = 6.8m, PackingWeightGrams = 0.3m,
            UnitPriceUSD = 92.625m, TotalPriceUSD = 3705.00m,
            ProductionStatus = "Pending", Sequence = 2
        });
        db.DvnOrders.Add(ord1);
        await db.SaveChangesAsync();

        // ── INQUIRY 2: Rajesh Jewellers, Jaipur ──────────────────
        inqSeq.LastNumber++;
        var inq2 = new DVN.EOS.Web.Infrastructure.Sales.SalesInquiry
        {
            InquiryNo  = $"{inqSeq.Prefix}{inqSeq.LastNumber.ToString().PadLeft(inqSeq.PadLength,'0')}",
            TenantId   = tenantId.Value,
            CustomerName    = "Rajesh Sharma",
            CustomerCompany = "Rajesh Jewellers Pvt Ltd",
            CustomerEmail   = "rajesh@rajeshjewellers.in",
            CustomerPhone   = "+91-9876543210",
            Source     = "Exhibition",
            DomainId   = 1,
            Status     = "New",
            RequiredByDate = DateOnly.FromDateTime(DateTime.Today.AddDays(30)),
            Notes      = "Met at IIJS Mumbai 2025. Interested in temple jewellery collection. Needs samples first.",
            CreatedAt  = DateTimeOffset.UtcNow.AddDays(-3),
            CreatedBy  = userId
        };
        inq2.Specs.Add(new DVN.EOS.Web.Infrastructure.Sales.SalesInquirySpec
        {
            DesignSKU = "", DesignTitle = "Temple Necklace Set",
            CategoryName = "Necklace", MetalName = "Gold", KaratName = "22K", ToneName = "Yellow",
            Quantity = 24, Unit = "Pcs", TotalPcs = 24,
            TargetPricePerPcUSD = 450.00m, Sequence = 1,
            SpecNotes = "Traditional temple design with ruby & emerald accents"
        });
        inq2.Specs.Add(new DVN.EOS.Web.Infrastructure.Sales.SalesInquirySpec
        {
            DesignSKU = "", DesignTitle = "Jhumka Earrings",
            CategoryName = "Earring", MetalName = "Gold", KaratName = "22K", ToneName = "Yellow",
            Quantity = 48, Unit = "Pcs", TotalPcs = 48,
            TargetPricePerPcUSD = 120.00m, Sequence = 2,
            SpecNotes = "Traditional bell jhumka with meenakari work"
        });
        db.SalesInquiries.Add(inq2);

        // ── INQUIRY 3: Fatima Jewellery, Kuwait ──────────────────
        inqSeq.LastNumber++;
        var inq3 = new DVN.EOS.Web.Infrastructure.Sales.SalesInquiry
        {
            InquiryNo  = $"{inqSeq.Prefix}{inqSeq.LastNumber.ToString().PadLeft(inqSeq.PadLength,'0')}",
            TenantId   = tenantId.Value,
            CustomerName    = "Fatima Al Rashid",
            CustomerCompany = "Al Rashid Jewellery Co",
            CustomerEmail   = "fatima@alrashidjewellery.com",
            CustomerPhone   = "+965-9988-7766",
            Source     = "Email",
            DomainId   = 1,
            Status     = "New",
            RequiredByDate = DateOnly.FromDateTime(DateTime.Today.AddDays(60)),
            Notes      = "Eid collection order. Wants exclusive designs not available elsewhere.",
            CreatedAt  = DateTimeOffset.UtcNow.AddDays(-1),
            CreatedBy  = userId
        };
        inq3.Specs.Add(new DVN.EOS.Web.Infrastructure.Sales.SalesInquirySpec
        {
            DesignSKU = "", DesignTitle = "Diamond Tennis Bracelet",
            CategoryName = "Bracelet", MetalName = "Gold", KaratName = "18K", ToneName = "White",
            Quantity = 20, Unit = "Pcs", TotalPcs = 20,
            TargetPricePerPcUSD = 380.00m, Sequence = 1,
            SpecNotes = "4-prong channel set, 0.10ct each, F-G colour VS2"
        });
        db.SalesInquiries.Add(inq3);

        await db.SaveChangesAsync();
        logger.LogInformation("Seeded DVN Sales demo data: 3 inquiries, 1 quotation, 1 PI, 1 order.");
    }
}
