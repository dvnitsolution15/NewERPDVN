// â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
// Phase 4 â€” DVN Sales Flow Entities
// Schema: sales  |  Int PKs  |  Plain POCOs
// Flow: Inquiry â†’ Quotation (QT000001) â†’ ProformaInvoice â†’ Order
// â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

namespace DVN.EOS.Web.Infrastructure.Sales;

public class SalesSequence
{
    public int SequenceId { get; set; }
    public string SequenceCode { get; set; } = "";
    public int LastNumber { get; set; } = 0;
    public string Prefix { get; set; } = "";
    public int PadLength { get; set; } = 6;
}

public class SalesInquiry
{
    public int InquiryId { get; set; }
    public string InquiryNo { get; set; } = "";
    public Guid TenantId { get; set; }
    public Guid? CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public string? CustomerEmail { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerCompany { get; set; }
    public int DomainId { get; set; } = 1;
    public string Source { get; set; } = "Manual";
    public string Status { get; set; } = "New";
    public Guid? RfqId { get; set; }
    public DateOnly? RequiredByDate { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid CreatedBy { get; set; }
    public ICollection<SalesInquirySpec> Specs { get; set; } = new List<SalesInquirySpec>();
    public ICollection<SalesInquiryImage> Images { get; set; } = new List<SalesInquiryImage>();
}

public class SalesInquiryImage
{
    public int ImageId { get; set; }
    public int InquiryId { get; set; }
    public int? SpecId { get; set; }
    public string FileName { get; set; } = "";
    public string StoredPath { get; set; } = "";
    public string? Caption { get; set; }
    public long FileSizeBytes { get; set; }
    public string ContentType { get; set; } = "image/jpeg";
    public DateTimeOffset UploadedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class SalesInquirySpec
{
    public int SpecId { get; set; }
    public int InquiryId { get; set; }
    public string DesignSKU { get; set; } = "";
    public Guid? DesignId { get; set; }
    public string? DesignTitle { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public int MetalId { get; set; }
    public string MetalName { get; set; } = "";
    public int KaratId { get; set; }
    public string KaratName { get; set; } = "";
    public int ToneId { get; set; }
    public string ToneName { get; set; } = "";
    public string? Size { get; set; }
    public int Quantity { get; set; } = 1;
    public string Unit { get; set; } = "Pcs";
    public int TotalPcs { get; set; } = 1;
    public decimal? TargetPricePerPcUSD { get; set; }
    public string? SpecNotes { get; set; }
    public int Sequence { get; set; }
}

public class SalesQuotation
{
    public int QuotationId { get; set; }
    public string QuotationNo { get; set; } = "";
    public Guid TenantId { get; set; }
    public int? InquiryId { get; set; }
    public Guid? CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public string? CustomerEmail { get; set; }
    public int DomainId { get; set; } = 1;
    public int GradeId { get; set; } = 2;
    public DateOnly QuotationDate { get; set; }
    public DateOnly ValidUntilDate { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal ExchangeRateINR { get; set; } = 84.50m;
    public decimal SubTotalINR { get; set; }
    public decimal SubTotalUSD { get; set; }
    public decimal DiscountPct { get; set; }
    public decimal TotalValueINR { get; set; }
    public decimal TotalValueUSD { get; set; }
    public string? PaymentTerms { get; set; }
    public string? DeliveryTerms { get; set; }
    public string? Remarks { get; set; }
    public string Status { get; set; } = "Draft";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid CreatedBy { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public ICollection<SalesQuotationLine> Lines { get; set; } = new List<SalesQuotationLine>();
}

public class SalesQuotationLine
{
    public int LineId { get; set; }
    public int QuotationId { get; set; }
    public string DesignSKU { get; set; } = "";
    public Guid? DesignId { get; set; }
    public string Description { get; set; } = "";
    public string? ImageUrl { get; set; }
    public string MetalSpec { get; set; } = "";
    public string? StoneSpec { get; set; }
    public string? Size { get; set; }
    public int Quantity { get; set; }
    public string Unit { get; set; } = "Pcs";
    public int TotalPcs { get; set; }
    public decimal NetWeightGrams { get; set; }
    public decimal TotalWeightGrams { get; set; }
    public decimal UnitPriceINR { get; set; }
    public decimal UnitPriceUSD { get; set; }
    public decimal TotalPriceINR { get; set; }
    public decimal TotalPriceUSD { get; set; }
    public int? WebPriceId { get; set; }
    public int GradeId { get; set; }
    public int Sequence { get; set; }
    // Master Development Charges (one-time setup cost per design)
    public decimal CadChargesUSD { get; set; }
    public decimal CamChargesUSD { get; set; }
    public decimal SiliconMouldChargesUSD { get; set; }
    public decimal SilverMasterChargesUSD { get; set; }
    public decimal RubberMouldChargesUSD { get; set; }
    public decimal FinalDieChargesUSD { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal MasterDevTotalUSD => CadChargesUSD + CamChargesUSD + SiliconMouldChargesUSD + SilverMasterChargesUSD + RubberMouldChargesUSD + FinalDieChargesUSD;
    // Stone / Chain / Findings per-piece costs (stored from calculator or manually entered)
    public decimal StoneCostUSD { get; set; }
    public decimal ChainCostUSD { get; set; }
    public decimal FindingsCostUSD { get; set; }
    public string? StoneDetails { get; set; }   // JSON array of stone entries: [{name,shape,size,color,qty,unitCost}]
    public string? ChainDetails { get; set; }   // JSON array of chain entries: [{name,length,material,qty,unitCost}]
    public string? FindingsDetails { get; set; } // JSON array of finding entries: [{name,qty,unitCost,imageUrl}]
}

public class PIQuotation
{
    public int PIId { get; set; }
    public int QuotationId { get; set; }
    public SalesProformaInvoice PI { get; set; } = null!;
    public SalesQuotation Quotation { get; set; } = null!;
}

public class SalesProformaInvoice
{
    public int PIId { get; set; }
    public string PINo { get; set; } = "";
    public Guid TenantId { get; set; }
    public Guid? CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public string? CustomerAddress { get; set; }
    public string? CustomerCity { get; set; }
    public string? CustomerCountry { get; set; }
    public int DomainId { get; set; } = 1;
    public DateOnly PIDate { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public DateOnly? ExpectedDeliveryDate { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal ExchangeRateINR { get; set; }
    public decimal SubTotalUSD { get; set; }
    public decimal ShippingChargesUSD { get; set; }
    public decimal OtherChargesUSD { get; set; }
    public decimal TotalPayableUSD { get; set; }
    public decimal? AdvanceRequiredPct { get; set; }
    public decimal? AdvanceAmountUSD { get; set; }
    public decimal? BalanceDueUSD { get; set; }
    public string? PaymentTerms { get; set; }
    public string? BankingDetails { get; set; }
    public string? ShippingTerms { get; set; }
    public string? PortOfLoading { get; set; }
    public string? PortOfDischarge { get; set; }
    public string Status { get; set; } = "Draft";
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid CreatedBy { get; set; }
    public ICollection<SalesPILine> Lines { get; set; } = new List<SalesPILine>();
    public ICollection<PIQuotation> Quotations { get; set; } = new List<PIQuotation>();
}

public class SalesPILine
{
    public int PILineId { get; set; }
    public int PIId { get; set; }
    public string DesignSKU { get; set; } = "";
    public Guid? DesignId { get; set; }
    public string Description { get; set; } = "";
    public string MetalSpec { get; set; } = "";
    public string? StoneSpec { get; set; }
    public string? Size { get; set; }
    public int Quantity { get; set; }
    public string Unit { get; set; } = "Pcs";
    public int TotalPcs { get; set; }
    public decimal NetWeightGrams { get; set; }
    public decimal PackingWeightGrams { get; set; }
    public decimal UnitPriceUSD { get; set; }
    public decimal TotalPriceUSD { get; set; }
    public string? HSCode { get; set; }
    public int Sequence { get; set; }
}

public class DvnOrder
{
    public int DvnOrderId { get; set; }
    public string OrderNo { get; set; } = "";
    public Guid TenantId { get; set; }
    public int PIId { get; set; }
    public Guid? CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public int DomainId { get; set; } = 1;
    public DateOnly OrderDate { get; set; }
    public DateOnly? RequiredDeliveryDate { get; set; }
    public DateOnly? ConfirmedDeliveryDate { get; set; }
    public DateOnly? ActualDeliveryDate { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal ExchangeRateINR { get; set; }
    public decimal TotalValueUSD { get; set; }
    public decimal AdvancePaidUSD { get; set; }
    public decimal BalanceDueUSD { get; set; }
    public string Status { get; set; } = "Confirmed";
    public string? SpecialInstructions { get; set; }
    public string? CancellationReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid CreatedBy { get; set; }
    public ICollection<DvnOrderLine> Lines { get; set; } = new List<DvnOrderLine>();
}

public class DvnOrderLine
{
    public int OrderLineId { get; set; }
    public int DvnOrderId { get; set; }
    public string DesignSKU { get; set; } = "";
    public Guid? DesignId { get; set; }
    public string Description { get; set; } = "";
    public string MetalSpec { get; set; } = "";
    public string? StoneSpec { get; set; }
    public string? Size { get; set; }
    public int Quantity { get; set; }
    public string Unit { get; set; } = "Pcs";
    public int TotalPcs { get; set; }
    public decimal NetWeightGrams { get; set; }
    public decimal PackingWeightGrams { get; set; }
    public decimal UnitPriceUSD { get; set; }
    public decimal TotalPriceUSD { get; set; }
    public string ProductionStatus { get; set; } = "Pending";
    public int? ProductionOrderId { get; set; }
    public int Sequence { get; set; }
}

