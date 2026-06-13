namespace DVN.EOS.SharedKernel.Constants;

public static class PermissionCodes
{
    public static class IAM
    {
        public const string UsersView = "iam.users.view";
        public const string UsersCreate = "iam.users.create";
        public const string UsersEdit = "iam.users.edit";
        public const string UsersDeactivate = "iam.users.deactivate";
        public const string UsersAdmin = "iam.users.admin";
        public const string RolesView = "iam.roles.view";
        public const string RolesCreate = "iam.roles.create";
        public const string RolesEdit = "iam.roles.edit";
        public const string RolesDelete = "iam.roles.delete";
        public const string PermissionsView = "iam.permissions.view";
        public const string SessionsView = "iam.sessions.view";
        public const string SessionsTerminate = "iam.sessions.terminate";
        public const string AuditLogView = "iam.auditlog.view";
        public const string MFAConfigure = "iam.mfa.configure";
    }

    public static class PLM
    {
        public const string DesignRequestsView = "plm.designrequests.view";
        public const string DesignRequestsCreate = "plm.designrequests.create";
        public const string DesignRequestsAssign = "plm.designrequests.assign";
        public const string DesignRequestsApprove = "plm.designrequests.approve";
        public const string DesignRequestsReject = "plm.designrequests.reject";
        public const string DesignsView = "plm.designs.view";
        public const string DesignsCreate = "plm.designs.create";
        public const string DesignsEdit = "plm.designs.edit";
        public const string DesignsApprove = "plm.designs.approve";
        public const string DesignsRetire = "plm.designs.retire";
        public const string DesignsExport = "plm.designs.export";
        public const string BOMView = "plm.bom.view";
        public const string BOMEdit = "plm.bom.edit";
        public const string CADFilesView = "plm.cadfiles.view";
        public const string CADFilesDownload = "plm.cadfiles.download";
        public const string CADFilesUpload = "plm.cadfiles.upload";
        public const string MoldsView = "plm.molds.view";
        public const string MoldsCreate = "plm.molds.create";
        public const string MoldsEdit = "plm.molds.edit";
        public const string MoldsRetire = "plm.molds.retire";
        public const string MoldsMaintenance = "plm.molds.maintenance";
        public const string CollectionsView = "plm.collections.view";
        public const string CollectionsManage = "plm.collections.manage";
    }

    public static class Costing
    {
        public const string CostingsView = "costing.costings.view";
        public const string CostingsCreate = "costing.costings.create";
        public const string CostingsEdit = "costing.costings.edit";
        public const string CostingsApprove = "costing.costings.approve";
        public const string CostingsReject = "costing.costings.reject";
        public const string CostingsExport = "costing.costings.export";
        public const string RatesView = "costing.rates.view";
        public const string RatesOverride = "costing.rates.override";
        public const string LaborRatesConfigure = "costing.laborrates.configure";
        public const string MachineRatesConfigure = "costing.machinerates.configure";
        public const string OverheadConfigure = "costing.overhead.configure";
        public const string MarginsConfigure = "costing.margins.configure";
        public const string ScenariosCreate = "costing.scenarios.create";
    }

    public static class Commercial
    {
        public const string RFQView = "commercial.rfq.view";
        public const string RFQCreate = "commercial.rfq.create";
        public const string RFQAssign = "commercial.rfq.assign";
        public const string RFQApprove = "commercial.rfq.approve";
        public const string RFQMarkWon = "commercial.rfq.markwon";
        public const string RFQMarkLost = "commercial.rfq.marklost";
        public const string RFQExport = "commercial.rfq.export";
        public const string QuotationsView = "commercial.quotations.view";
        public const string QuotationsGenerate = "commercial.quotations.generate";
        public const string QuotationsSend = "commercial.quotations.send";
        public const string PIView = "commercial.pi.view";
        public const string PIGenerate = "commercial.pi.generate";
        public const string PISend = "commercial.pi.send";
        public const string OrdersView = "commercial.orders.view";
        public const string OrdersConfirm = "commercial.orders.confirm";
        public const string OrdersAmend = "commercial.orders.amend";
        public const string OrdersApproveAmendment = "commercial.orders.approve_amendment";
        public const string OrdersCancel = "commercial.orders.cancel";
        public const string OrdersExport = "commercial.orders.export";
        public const string OrdersProfitabilityView = "commercial.orders.profitability.view";
        public const string AnalyticsView = "commercial.analytics.view";
    }

    public static class MES
    {
        public const string OrdersView = "mes.orders.view";
        public const string OrdersCreate = "mes.orders.create";
        public const string OrdersSchedule = "mes.orders.schedule";
        public const string OrdersHold = "mes.orders.hold";
        public const string OrdersCancel = "mes.orders.cancel";
        public const string OrdersExport = "mes.orders.export";
        public const string JobCardsView = "mes.jobcards.view";
        public const string JobCardsStart = "mes.jobcards.start";
        public const string JobCardsComplete = "mes.jobcards.complete";
        public const string JobCardsIssueMaterial = "mes.jobcards.issue_material";
        public const string JobCardsReturnMaterial = "mes.jobcards.return_material";
        public const string JobCardsUploadMedia = "mes.jobcards.upload_media";
        public const string JobCardsRecordRework = "mes.jobcards.record_rework";
        public const string RoutingsView = "mes.routings.view";
        public const string RoutingsConfigure = "mes.routings.configure";
        public const string WorkstationsView = "mes.workstations.view";
        public const string WorkstationsConfigure = "mes.workstations.configure";
        public const string MachinesView = "mes.machines.view";
        public const string MachinesConfigure = "mes.machines.configure";
        public const string AnalyticsView = "mes.analytics.view";
        public const string MediaView = "mes.media.view";
        public const string MediaShare = "mes.media.share";
    }

    public static class Metal
    {
        public const string LedgerView = "metal.ledger.view";
        public const string LedgerAdjust = "metal.ledger.adjust";
        public const string LedgerReceipt = "metal.ledger.receipt";
        public const string LedgerExport = "metal.ledger.export";
        public const string BalanceView = "metal.balance.view";
        public const string RecoveryRecord = "metal.recovery.record";
        public const string FixingView = "metal.fixing.view";
        public const string FixingRecord = "metal.fixing.record";
        public const string LossAuthorize = "metal.loss.authorize";
        public const string ReportsView = "metal.reports.view";
        public const string ReportsExport = "metal.reports.export";
    }

    public static class Quality
    {
        public const string IQCView = "quality.iqc.view";
        public const string IQCPerform = "quality.iqc.perform";
        public const string ProcessQCView = "quality.processqc.view";
        public const string ProcessQCPerform = "quality.processqc.perform";
        public const string FinalQCView = "quality.finalqc.view";
        public const string FinalQCPerform = "quality.finalqc.perform";
        public const string FinalQCCertificate = "quality.finalqc.certificate";
        public const string DefectsView = "quality.defects.view";
        public const string DefectsConfigure = "quality.defects.configure";
        public const string CAPAView = "quality.capa.view";
        public const string CAPACreate = "quality.capa.create";
        public const string CAPAUpdate = "quality.capa.update";
        public const string CAPAClose = "quality.capa.close";
        public const string AnalyticsView = "quality.analytics.view";
        public const string Export = "quality.data.export";
    }

    public static class Finance
    {
        public const string InvoicesView = "finance.invoices.view";
        public const string InvoicesCreate = "finance.invoices.create";
        public const string InvoicesApprove = "finance.invoices.approve";
        public const string InvoicesReverse = "finance.invoices.reverse";
        public const string PaymentsView = "finance.payments.view";
        public const string PaymentsRecord = "finance.payments.record";
        public const string ARView = "finance.ar.view";
        public const string ARExport = "finance.ar.export";
        public const string APView = "finance.ap.view";
        public const string APRecord = "finance.ap.record";
        public const string APApprove = "finance.ap.approve";
        public const string APPaymentRun = "finance.ap.paymentrun";
        public const string ReportsView = "finance.reports.view";
        public const string ReportsExport = "finance.reports.export";
        public const string GoldLoansView = "finance.goldloans.view";
        public const string GoldLoansManage = "finance.goldloans.manage";
    }

    public static class CRM
    {
        public const string CustomersView = "crm.customers.view";
        public const string CustomersCreate = "crm.customers.create";
        public const string CustomersEdit = "crm.customers.edit";
        public const string CustomersCreditManage = "crm.customers.credit.manage";
        public const string CustomersNDAManage = "crm.customers.nda.manage";
        public const string CustomersTierManage = "crm.customers.tier.manage";
        public const string CustomersPortalCreate = "crm.customers.portal.create";
        public const string CustomersExport = "crm.customers.export";
        public const string CommunicationsView = "crm.communications.view";
        public const string CommunicationsCreate = "crm.communications.create";
        public const string ProfitabilityView = "crm.profitability.view";
        public const string RMAView = "crm.rma.view";
        public const string RMAIssue = "crm.rma.issue";
        public const string RMAReceive = "crm.rma.receive";
        public const string RepairsView = "crm.repairs.view";
        public const string RepairsManage = "crm.repairs.manage";
        public const string Export = "crm.data.export";
        public const string ComplaintsView = "crm.complaints.view";
        public const string ComplaintsCreate = "crm.complaints.create";
        public const string ComplaintsAssign = "crm.complaints.assign";
        public const string ComplaintsInvestigate = "crm.complaints.investigate";
        public const string ComplaintsResolve = "crm.complaints.resolve";
        public const string ComplaintsEscalate = "crm.complaints.escalate";
        public const string WarrantyView = "crm.warranty.view";
        public const string WarrantyManage = "crm.warranty.manage";
    }

    public static class Portal
    {
        public const string RFQView = "portal.rfq.view";
        public const string RFQSubmit = "portal.rfq.submit";
        public const string QuotationsView = "portal.quotations.view";
        public const string QuotationsAccept = "portal.quotations.accept";
        public const string OrdersView = "portal.orders.view";
        public const string OrdersConfirm = "portal.orders.confirm";
        public const string ShipmentsView = "portal.shipments.view";
        public const string InvoicesView = "portal.invoices.view";
        public const string DocumentsView = "portal.documents.view";
        public const string QCCertificatesView = "portal.qccertificates.view";
        public const string WarrantyView = "portal.warranty.view";
        public const string ComplaintsView = "portal.complaints.view";
        public const string ComplaintsSubmit = "portal.complaints.submit";
        public const string DesignsView = "portal.designs.view";
        public const string ProductionMediaView = "portal.production.media.view";
    }

    public static class Shipping
    {
        public const string ShipmentsView = "shipping.shipments.view";
        public const string ShipmentsCreate = "shipping.shipments.create";
        public const string ShipmentsBook = "shipping.shipments.book";
        public const string ShipmentsCancel = "shipping.shipments.cancel";
        public const string DocumentsGenerate = "shipping.documents.generate";
        public const string DocumentsView = "shipping.documents.view";
        public const string TrackingView = "shipping.tracking.view";
        public const string TrackingUpdate = "shipping.tracking.update";
        public const string CustomsView = "shipping.customs.view";
        public const string CustomsRecord = "shipping.customs.record";
        public const string LandedCostView = "shipping.landedcost.view";
        public const string LandedCostFinalize = "shipping.landedcost.finalize";
        public const string Export = "shipping.data.export";
    }

    public static class HR
    {
        public const string EmployeesView = "hr.employees.view";
        public const string EmployeesCreate = "hr.employees.create";
        public const string EmployeesEdit = "hr.employees.edit";
        public const string EmployeesTerminate = "hr.employees.terminate";
        public const string EmployeesExport = "hr.employees.export";
        public const string SalaryView = "hr.salary.view";
        public const string SalaryRevise = "hr.salary.revise";
        public const string PromotionsView = "hr.promotions.view";
        public const string PromotionsRecord = "hr.promotions.record";
        public const string SkillsView = "hr.skills.view";
        public const string SkillsCertify = "hr.skills.certify";
        public const string AttendanceView = "hr.attendance.view";
        public const string AttendanceMark = "hr.attendance.mark";
        public const string AttendanceApprove = "hr.attendance.approve";
        public const string LeaveView = "hr.leave.view";
        public const string LeaveApply = "hr.leave.apply";
        public const string LeaveApprove = "hr.leave.approve";
        public const string LeaveConfigure = "hr.leave.configure";
        public const string PayrollView = "hr.payroll.view";
        public const string PayrollRun = "hr.payroll.run";
        public const string PayrollFinalize = "hr.payroll.finalize";
        public const string PayrollExport = "hr.payroll.export";
        public const string TrainingView = "hr.training.view";
        public const string TrainingRecord = "hr.training.record";
        public const string ReportsView = "hr.reports.view";
    }

    public static class Intelligence
    {
        public const string DashboardView = "intelligence.dashboard.view";
        public const string KPIView = "intelligence.kpi.view";
        public const string AlertsView = "intelligence.alerts.view";
        public const string AnalyticsView = "intelligence.analytics.view";
        public const string PowerBIView = "intelligence.powerbi.view";
        public const string Export = "intelligence.data.export";
        public const string Configure = "intelligence.settings.configure";
    }

    public static class Inventory
    {
        public const string ItemsView = "inventory.items.view";
        public const string ItemsCreate = "inventory.items.create";
        public const string ItemsEdit = "inventory.items.edit";
        public const string ItemsDeactivate = "inventory.items.deactivate";
        public const string LedgerView = "inventory.ledger.view";
        public const string LedgerAdjust = "inventory.ledger.adjust";
        public const string LedgerTransfer = "inventory.ledger.transfer";
        public const string StockCountView = "inventory.stockcount.view";
        public const string StockCountCreate = "inventory.stockcount.create";
        public const string StockCountApprove = "inventory.stockcount.approve";
        public const string LocationsConfigure = "inventory.locations.configure";
        public const string BarcodesManage = "inventory.barcodes.manage";
        public const string Export = "inventory.data.export";
        public const string AlertsView = "inventory.alerts.view";
    }
}
