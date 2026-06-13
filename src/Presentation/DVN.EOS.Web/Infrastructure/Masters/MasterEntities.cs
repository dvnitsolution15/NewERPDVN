namespace DVN.EOS.Web.Infrastructure.Masters;

// ═══════════════════════════════════════════════════════════════════════
// Phase 2 — Master Data Entities
// All use int PKs (auto-increment). Plain POCOs — no DDD aggregates.
// SQL schema: masters
// ═══════════════════════════════════════════════════════════════════════

public class MasterCategory
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
}

public class MasterSubcategory
{
    public int SubcategoryId { get; set; }
    public int CategoryId { get; set; }
    public string SubcategoryName { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public MasterCategory? Category { get; set; }
}

public class MasterMetal
{
    public int MetalId { get; set; }
    public string MetalName { get; set; } = string.Empty;
    public string? MetalCode { get; set; }
    public bool IsActive { get; set; } = true;
}

public class MasterMetalKarat
{
    public int KaratId { get; set; }
    public int MetalId { get; set; }
    public string KaratName { get; set; } = string.Empty;
    public decimal KaratValue { get; set; }
    public bool IsActive { get; set; } = true;
    public MasterMetal? Metal { get; set; }
}

public class MasterMetalTone
{
    public int ToneId { get; set; }
    public string ToneName { get; set; } = string.Empty;
    public string? ColorHex { get; set; }
    public bool IsActive { get; set; } = true;
}

public class MasterMetalChartValue
{
    public int ChartValueId { get; set; }
    public int MetalId { get; set; }
    public int KaratId { get; set; }
    public decimal ChartValue { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public MasterMetal? Metal { get; set; }
    public MasterMetalKarat? Karat { get; set; }
}

public class MasterDailyMetalRate
{
    public int RateId { get; set; }
    public int MetalId { get; set; }
    public int KaratId { get; set; }
    public DateOnly RateDate { get; set; }
    public decimal KitcoRateUSD { get; set; }
    public decimal OunceRate { get; set; } = 31.1035m;
    public decimal DollarRate { get; set; }
    public decimal? RatePerGramINR { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public MasterMetal? Metal { get; set; }
    public MasterMetalKarat? Karat { get; set; }
}

public class MasterMetalTaxCharge
{
    public int TaxId { get; set; }
    public int MetalId { get; set; }
    public int DomainId { get; set; } = 1;
    public decimal ImportDutyPct { get; set; }
    public decimal OctroiPct { get; set; }
    public decimal VATPct { get; set; }
    public decimal ExcisePct { get; set; }
    public decimal GSTPct { get; set; } = 3.0m;
    public DateOnly EffectiveDate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? CreatedAt { get; set; }
    public MasterMetal? Metal { get; set; }
}

public class MasterStone
{
    public int StoneId { get; set; }
    public string StoneName { get; set; } = string.Empty;
    public string? StoneCode { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
}

public class MasterStoneShape
{
    public int ShapeId { get; set; }
    public string ShapeName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public class MasterStoneSize
{
    public int SizeId { get; set; }
    public string SizeName { get; set; } = string.Empty;
    public decimal? SizeMM { get; set; }
    public bool IsActive { get; set; } = true;
}

public class MasterStoneColor
{
    public int ColorId { get; set; }
    public string ColorName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public class MasterStoneClarity
{
    public int ClarityId { get; set; }
    public string ClarityName { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
}

public class MasterStonePriceMaster
{
    public int PriceId { get; set; }
    public int StoneId { get; set; }
    public int ShapeId { get; set; }
    public int SizeId { get; set; }
    public int ColorId { get; set; }
    public int ClarityId { get; set; }
    public int VendorId { get; set; } = 1;
    public int DomainId { get; set; } = 1;
    public decimal Price { get; set; }
    public string PriceCurrency { get; set; } = "INR";
    public DateOnly EffectiveDate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public MasterStone? Stone { get; set; }
    public MasterStoneShape? Shape { get; set; }
    public MasterStoneSize? Size { get; set; }
    public MasterStoneColor? Color { get; set; }
    public MasterStoneClarity? Clarity { get; set; }
}

public class MasterGrade
{
    public int GradeId { get; set; }
    public string GradeCode { get; set; } = string.Empty;
    public string GradeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class MasterWebsiteDomain
{
    public int DomainId { get; set; }
    public string DomainName { get; set; } = string.Empty;
    public string? DomainUrl { get; set; }
    public string BuyingUnit { get; set; } = "Pcs";
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? CreatedAt { get; set; }
}

public class MasterStoneVendor
{
    public int VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

// ═══════════════════════════════════════════════════════════════════════
// Phase 3 — Pricing Engine Entities
// ═══════════════════════════════════════════════════════════════════════

public class MasterProductionProcess
{
    public int ProcessId { get; set; }
    public string ProcessName { get; set; } = string.Empty;
    public string ProcessCode { get; set; } = string.Empty;
    public bool IsDefault { get; set; } = false;
    public bool IsActive { get; set; } = true;
}

public class MasterProductionCombination
{
    public int CombinationId { get; set; }
    public int ProcessId { get; set; }
    public string CombinationName { get; set; } = string.Empty;
    public bool IsDefault { get; set; } = false;
    public bool IsActive { get; set; } = true;
    public MasterProductionProcess? Process { get; set; }
}

public class MasterLabourType
{
    public int LabourTypeId { get; set; }
    public int CategoryId { get; set; }
    public string LabourBasis { get; set; } = "PerGram"; // 'PerPiece' or 'PerGram'
    public bool IsActive { get; set; } = true;
    public MasterCategory? Category { get; set; }
}

public class MasterLabourRate
{
    public int RateId { get; set; }
    public int CategoryId { get; set; }
    public int MetalId { get; set; }
    public int KaratId { get; set; }
    public int ProcessId { get; set; } = 13;
    public int CombinationId { get; set; } = 19;
    public int DomainId { get; set; } = 1;
    public int GradeId { get; set; }
    public string LabourBasis { get; set; } = "PerGram";
    public decimal PerGramRate { get; set; } = 0m;
    public decimal PerPieceRate { get; set; } = 0m;
    public DateOnly EffectiveDate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class MasterSettingCharge
{
    public int ChargeId { get; set; }
    public int DomainId { get; set; } = 1;
    public int ProcessId { get; set; } = 13;
    public int StoneShapeId { get; set; }
    public int StoneId { get; set; }
    public decimal SizeFromMM { get; set; }
    public decimal SizeToMM { get; set; }
    public int GradeId { get; set; }
    public decimal ChargePerStoneINR { get; set; }
    public bool IsActive { get; set; } = true;
    public DateOnly EffectiveDate { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class MasterPlatingRate
{
    public int PlatingRateId { get; set; }
    public int MetalId { get; set; }
    public int CategoryId { get; set; }
    public decimal WidthFromMM { get; set; } = 0m;
    public decimal WidthToMM { get; set; } = 999m;
    public int OverlayPatternId { get; set; } = 2;
    public int SubPatternId { get; set; } = 3;
    public int DomainId { get; set; } = 1;
    public decimal PricePerPieceINR { get; set; } = 0m;
    public decimal PricePerGramINR { get; set; } = 0m;
    public bool IsActive { get; set; } = true;
    public DateOnly EffectiveDate { get; set; }
}

public class MasterPackingRate
{
    public int PackingRateId { get; set; }
    public int CategoryId { get; set; }
    public int DomainId { get; set; } = 1;
    public decimal PricePerPieceINR { get; set; }
    public bool IsActive { get; set; } = true;
    public DateOnly EffectiveDate { get; set; }
}

public class MasterMarginRate
{
    public int MarginId { get; set; }
    public int DomainId { get; set; } = 1;
    public int GradeId { get; set; }
    public string MarginBasis { get; set; } = "Percent";
    public decimal MarginValue { get; set; }
    public bool IsActive { get; set; } = true;
    public DateOnly EffectiveDate { get; set; }
}

public class MasterWebPriceMaster
{
    public int WebPriceId { get; set; }
    public Guid DesignId { get; set; }
    public int DomainId { get; set; }
    public int GradeId { get; set; }
    public int MetalId { get; set; }
    public int KaratId { get; set; }
    public int? ToneId { get; set; }
    public decimal MetalWeightGrams { get; set; }
    public decimal MetalPriceINR { get; set; }
    public decimal StonePriceINR { get; set; }
    public decimal SettingChargesINR { get; set; }
    public decimal LabourPriceINR { get; set; }
    public decimal PlatingPriceINR { get; set; }
    public decimal PackingPriceINR { get; set; }
    public decimal TotalCostINR { get; set; }
    public decimal MarginPct { get; set; }
    public decimal MarginAmtINR { get; set; }
    public decimal FinalPriceINR { get; set; }
    public decimal FinalPriceUSD { get; set; }
    public decimal DollarRateUsed { get; set; }
    public decimal KitcoRateUsed { get; set; }
    public DateOnly RateDate { get; set; }
    public DateTimeOffset CalculatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsActive { get; set; } = true;
    public ICollection<MasterWebPriceStoneDetail> StoneDetails { get; set; } = new List<MasterWebPriceStoneDetail>();
}

public class MasterWebPriceStoneDetail
{
    public int DetailId { get; set; }
    public int WebPriceId { get; set; }
    public int StoneId { get; set; }
    public int ShapeId { get; set; }
    public int SizeId { get; set; }
    public int ColorId { get; set; }
    public int ClarityId { get; set; }
    public decimal Quantity { get; set; }
    public decimal PricePerPieceINR { get; set; }
    public decimal TotalPriceINR { get; set; }
    public decimal SettingChargeINR { get; set; }
    public MasterWebPriceMaster? WebPrice { get; set; }
}

// ═══════════════════════════════════════════════════════════════════════
// Stone / Chain / Findings Calculator Rate Tables
// ═══════════════════════════════════════════════════════════════════════

public class StoneCalcRate
{
    public int Id { get; set; }
    public Guid TenantId { get; set; }
    public string StoneName { get; set; } = "";       // CZ, Ruby, Emerald, Diamond, etc.
    public string? StoneShape { get; set; }            // Round Brilliant, Oval, Marquise, etc.
    public string? StoneSizeMM { get; set; }           // "1.5", "2.0", "3x2", etc.
    public string? StoneColor { get; set; }            // White, Red, Green, Blue, etc.
    public string? Clarity { get; set; }               // VS, SI, AAA, etc.
    public decimal WeightPerPieceCt { get; set; }      // carats per stone
    public decimal PricePerCaratUSD { get; set; }      // when pricing by carat
    public decimal PricePerPieceUSD { get; set; }      // when pricing per piece
    public string PricingBasis { get; set; } = "PerCarat"; // PerCarat | PerPiece
    public bool IsActive { get; set; } = true;
    public DateOnly EffectiveDate { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class ChainCalcRate
{
    public int Id { get; set; }
    public Guid TenantId { get; set; }
    public string ChainType { get; set; } = "";        // Figaro, Box, Rolo, Anchor, Curb, etc.
    public string MaterialType { get; set; } = "";     // GOLD_FILLED, SILVER, GOLD, etc.
    public string KaratLabel { get; set; } = "";       // GF10/14K, 925, 18K, etc.
    public decimal WidthMM { get; set; }
    public decimal WeightPerCmGrams { get; set; }
    public decimal PricePerCmUSD { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class FindingsCalcRate
{
    public int Id { get; set; }
    public Guid TenantId { get; set; }
    public string FindingsType { get; set; } = "";     // LobsterClasp, HookSnap, EarPost, EarNut, JumpRing, etc.
    public string? MaterialType { get; set; }          // GOLD_FILLED, SILVER, GOLD, etc.
    public string? KaratLabel { get; set; }            // GF10/14K, 925, 18K, etc.
    public decimal PricePerPieceUSD { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

// ═══════════════════════════════════════════════════════════════════════
// Price Calculator Master — simple quantity-wise price matrix
// Materials: Gold (multi-karat), Gold Filled, Silver, Silver Vermeil
// Qty tiers: 3 / 6 / 15 / 30 / 60 / 120 / 240 pcs
// ═══════════════════════════════════════════════════════════════════════

public class PriceCalcConfig
{
    public int Id { get; set; }
    public Guid TenantId { get; set; }
    public decimal GoldRate24KPerGram { get; set; } = 9000m;
    public decimal SilverRatePerGram { get; set; } = 90m;
    public decimal UsdRateINR { get; set; } = 84m;
    public decimal AudRateINR { get; set; } = 55m;
    public decimal MetalLossPct { get; set; } = 3m;
    public decimal LaborLossPct { get; set; } = 35m;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid? UpdatedBy { get; set; }
}

public class PriceCalcMaterial
{
    public int Id { get; set; }
    public Guid TenantId { get; set; }
    public string MaterialType { get; set; } = "";   // GOLD | GOLD_FILLED | SILVER | SILVER_VERMEIL
    public string MaterialName { get; set; } = "";   // display label
    public string KaratLabel { get; set; } = "";     // "18K", "925", "GF10/14K", etc.
    public decimal KaratFactor { get; set; } = 1m;  // gold: karat/24; others: 1
    public bool UseGoldRate { get; set; } = false;  // true for GOLD rows
    public decimal FixedRatePerGram { get; set; } = 0m;
    public decimal ProductionLossPct { get; set; } = 3m;  // % applied to pure 24K gold or pure silver rate
    public int SortOrder { get; set; } = 0;
    public bool IsActive { get; set; } = true;
}

public class PriceCalcLaborRate
{
    public int Id { get; set; }
    public Guid TenantId { get; set; }
    public string MaterialType { get; set; } = "";
    public string KaratLabel { get; set; } = "";
    public decimal LaborQty3 { get; set; }
    public decimal LaborQty6 { get; set; }
    public decimal LaborQty15 { get; set; }
    public decimal LaborQty30 { get; set; }
    public decimal LaborQty60 { get; set; }
    public decimal LaborQty120 { get; set; }
    public decimal LaborQty240 { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid? UpdatedBy { get; set; }
}
