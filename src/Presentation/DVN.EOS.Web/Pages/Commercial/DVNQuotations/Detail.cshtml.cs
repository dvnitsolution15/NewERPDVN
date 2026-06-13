using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace DVN.EOS.Web.Pages.Commercial.DVNQuotations;

[Authorize]
public class QuotationDetailModel(EosDbContext db, DvnQuotationPdfService pdf, IWebHostEnvironment env, SalesNumberService nums) : PageModel
{
    public SalesQuotation? Quotation { get; private set; }
    public bool IsLocked { get; private set; }
    public List<SalesInquiryImage> InquiryImages { get; private set; } = new();
    public List<SalesInquirySpec> InquirySpecs { get; private set; } = new();

    public PriceCalcConfig? CalcConfig { get; private set; }
    public List<PriceCalcMaterial> CalcMaterials { get; private set; } = new();
    public List<PriceCalcLaborRate> CalcLaborRates { get; private set; } = new();

    // Stone / Chain / Findings rates
    public List<StoneCalcRate> StoneRates { get; private set; } = new();
    public List<ChainCalcRate> ChainRates { get; private set; } = new();
    public List<FindingsCalcRate> FindingsRates { get; private set; } = new();

    public async Task OnGetAsync(int id)
    {
        Quotation = await db.SalesQuotations.Include(q => q.Lines).FirstOrDefaultAsync(q => q.QuotationId == id);
        IsLocked = await db.PIQuotations.AnyAsync(piq => piq.QuotationId == id);
        await LoadInquiryAssets(Quotation?.InquiryId);
        await LoadPriceCalcDataAsync(Quotation?.TenantId);
    }

    // ── Copy entire quotation ──────────────────────────────────────────
    public async Task<IActionResult> OnPostCopyAsync(int id)
    {
        var src = await db.SalesQuotations.Include(q => q.Lines)
            .FirstOrDefaultAsync(q => q.QuotationId == id);
        if (src is null) return NotFound();

        var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? Guid.Empty.ToString());

        var copy = new SalesQuotation
        {
            QuotationNo = await nums.NextQuotationNoAsync(),
            TenantId = src.TenantId,
            InquiryId = src.InquiryId,
            CustomerName = src.CustomerName,
            CustomerEmail = src.CustomerEmail,
            GradeId = src.GradeId,
            DomainId = src.DomainId,
            QuotationDate = DateOnly.FromDateTime(DateTime.Today),
            ValidUntilDate = DateOnly.FromDateTime(DateTime.Today.AddDays(30)),
            ExchangeRateINR = src.ExchangeRateINR,
            DiscountPct = src.DiscountPct,
            SubTotalINR = src.SubTotalINR,
            SubTotalUSD = src.SubTotalUSD,
            TotalValueINR = src.TotalValueINR,
            TotalValueUSD = src.TotalValueUSD,
            PaymentTerms = src.PaymentTerms,
            DeliveryTerms = src.DeliveryTerms,
            Remarks = src.Remarks,
            Status = "Draft",
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };

        foreach (var l in src.Lines.OrderBy(x => x.Sequence))
        {
            copy.Lines.Add(new SalesQuotationLine
            {
                DesignSKU = l.DesignSKU, DesignId = l.DesignId,
                Description = l.Description, ImageUrl = l.ImageUrl,
                MetalSpec = l.MetalSpec, StoneSpec = l.StoneSpec, Size = l.Size,
                Quantity = l.Quantity, Unit = l.Unit, TotalPcs = l.TotalPcs,
                NetWeightGrams = l.NetWeightGrams, TotalWeightGrams = l.TotalWeightGrams,
                UnitPriceINR = l.UnitPriceINR, UnitPriceUSD = l.UnitPriceUSD,
                TotalPriceINR = l.TotalPriceINR, TotalPriceUSD = l.TotalPriceUSD,
                GradeId = l.GradeId, Sequence = l.Sequence,
                CadChargesUSD = l.CadChargesUSD, CamChargesUSD = l.CamChargesUSD,
                SiliconMouldChargesUSD = l.SiliconMouldChargesUSD,
                SilverMasterChargesUSD = l.SilverMasterChargesUSD,
                RubberMouldChargesUSD = l.RubberMouldChargesUSD,
                FinalDieChargesUSD = l.FinalDieChargesUSD,
                StoneCostUSD = l.StoneCostUSD, ChainCostUSD = l.ChainCostUSD,
                FindingsCostUSD = l.FindingsCostUSD, StoneDetails = l.StoneDetails
            });
        }

        db.SalesQuotations.Add(copy);
        await db.SaveChangesAsync();
        TempData["Success"] = $"Copied as {copy.QuotationNo}. Edit and save to finalise.";
        return RedirectToPage("Create", new { editId = copy.QuotationId });
    }

    // ── Copy a single line ─────────────────────────────────────────────
    public async Task<IActionResult> OnPostCopyLineAsync(int id, int lineId)
    {
        if (await db.PIQuotations.AnyAsync(piq => piq.QuotationId == id))
        {
            TempData["Error"] = "This quotation is locked — cannot modify lines.";
            return RedirectToPage(new { id });
        }

        var line = await db.SalesQuotationLines
            .FirstOrDefaultAsync(l => l.LineId == lineId && l.QuotationId == id);
        if (line is null) return NotFound();

        var maxSeq = await db.SalesQuotationLines
            .Where(l => l.QuotationId == id).MaxAsync(l => (int?)l.Sequence) ?? 0;

        db.SalesQuotationLines.Add(new SalesQuotationLine
        {
            QuotationId = id,
            DesignSKU = line.DesignSKU, DesignId = line.DesignId,
            Description = line.Description, ImageUrl = line.ImageUrl,
            MetalSpec = line.MetalSpec, StoneSpec = line.StoneSpec, Size = line.Size,
            Quantity = line.Quantity, Unit = line.Unit, TotalPcs = line.TotalPcs,
            NetWeightGrams = line.NetWeightGrams, TotalWeightGrams = line.TotalWeightGrams,
            UnitPriceINR = line.UnitPriceINR, UnitPriceUSD = line.UnitPriceUSD,
            TotalPriceINR = line.TotalPriceINR, TotalPriceUSD = line.TotalPriceUSD,
            GradeId = line.GradeId, Sequence = maxSeq + 1,
            CadChargesUSD = line.CadChargesUSD, CamChargesUSD = line.CamChargesUSD,
            SiliconMouldChargesUSD = line.SiliconMouldChargesUSD,
            SilverMasterChargesUSD = line.SilverMasterChargesUSD,
            RubberMouldChargesUSD = line.RubberMouldChargesUSD,
            FinalDieChargesUSD = line.FinalDieChargesUSD,
            StoneCostUSD = line.StoneCostUSD, ChainCostUSD = line.ChainCostUSD,
            FindingsCostUSD = line.FindingsCostUSD, StoneDetails = line.StoneDetails
        });

        var qt = await db.SalesQuotations.Include(q => q.Lines)
            .FirstOrDefaultAsync(q => q.QuotationId == id);
        if (qt is not null)
        {
            qt.SubTotalUSD = qt.Lines.Sum(l => l.TotalPriceUSD) + line.TotalPriceUSD;
            qt.TotalValueUSD = qt.SubTotalUSD * (1 - qt.DiscountPct / 100);
        }

        await db.SaveChangesAsync();
        TempData["Success"] = "Line duplicated.";
        return RedirectToPage(new { id });
    }

    // ── Inline-edit a single line ──────────────────────────────────────
    public async Task<IActionResult> OnPostSaveLineAsync(int id, int lineId,
        string description, string? metalSpec, string? stoneSpec, string? size,
        int quantity, decimal netWeightGrams, decimal unitPriceUSD,
        decimal cadChargesUSD, decimal camChargesUSD, decimal siliconMouldChargesUSD,
        decimal silverMasterChargesUSD, decimal rubberMouldChargesUSD, decimal finalDieChargesUSD,
        decimal stoneCostUSD, decimal chainCostUSD, decimal findingsCostUSD, string? stoneDetails)
    {
        if (await db.PIQuotations.AnyAsync(piq => piq.QuotationId == id))
        {
            TempData["Error"] = "This quotation is locked — cannot modify lines.";
            return RedirectToPage(new { id });
        }

        var line = await db.SalesQuotationLines
            .FirstOrDefaultAsync(l => l.LineId == lineId && l.QuotationId == id);
        if (line is null) return NotFound();

        line.Description = description;
        line.MetalSpec = metalSpec ?? "";
        line.StoneSpec = stoneSpec;
        line.Size = size;
        line.Quantity = quantity;
        line.TotalPcs = line.Unit == "Dozen" ? quantity * 12 : quantity;
        line.NetWeightGrams = netWeightGrams;
        line.TotalWeightGrams = netWeightGrams * line.TotalPcs;
        line.UnitPriceUSD = unitPriceUSD;
        line.TotalPriceUSD = unitPriceUSD * line.TotalPcs;
        line.CadChargesUSD = cadChargesUSD;
        line.CamChargesUSD = camChargesUSD;
        line.SiliconMouldChargesUSD = siliconMouldChargesUSD;
        line.SilverMasterChargesUSD = silverMasterChargesUSD;
        line.RubberMouldChargesUSD = rubberMouldChargesUSD;
        line.FinalDieChargesUSD = finalDieChargesUSD;
        line.StoneCostUSD = stoneCostUSD;
        line.ChainCostUSD = chainCostUSD;
        line.FindingsCostUSD = findingsCostUSD;
        line.StoneDetails = stoneDetails;

        var qt = await db.SalesQuotations.Include(q => q.Lines)
            .FirstOrDefaultAsync(q => q.QuotationId == id);
        if (qt is not null)
        {
            qt.SubTotalUSD = qt.Lines.Sum(l => l.TotalPriceUSD);
            qt.TotalValueUSD = qt.SubTotalUSD * (1 - qt.DiscountPct / 100);
            qt.SubTotalINR = qt.Lines.Sum(l => l.TotalPriceINR);
            qt.TotalValueINR = qt.SubTotalINR * (1 - qt.DiscountPct / 100);
        }

        await db.SaveChangesAsync();
        TempData["Success"] = "Line updated.";
        return RedirectToPage(new { id });
    }

    // ── Update a single line's unit price (from price calculator) ─────
    public async Task<IActionResult> OnPostUpdateLinePriceAsync(int id, int lineId,
        decimal unitPriceUSD, decimal unitPriceINR)
    {
        if (await db.PIQuotations.AnyAsync(piq => piq.QuotationId == id))
        {
            TempData["Error"] = "This quotation is locked.";
            return RedirectToPage(new { id });
        }

        var line = await db.SalesQuotationLines
            .FirstOrDefaultAsync(l => l.LineId == lineId && l.QuotationId == id);
        if (line is null) return NotFound();

        line.UnitPriceUSD  = unitPriceUSD;
        line.UnitPriceINR  = unitPriceINR;
        line.TotalPriceUSD = unitPriceUSD * line.TotalPcs;
        line.TotalPriceINR = unitPriceINR * line.TotalPcs;

        var q = await db.SalesQuotations.Include(q => q.Lines)
            .FirstOrDefaultAsync(q => q.QuotationId == id);
        if (q is not null)
        {
            q.SubTotalUSD   = q.Lines.Sum(l => l.TotalPriceUSD);
            q.TotalValueUSD = q.SubTotalUSD * (1 - q.DiscountPct / 100);
            q.SubTotalINR   = q.Lines.Sum(l => l.TotalPriceINR);
            q.TotalValueINR = q.SubTotalINR * (1 - q.DiscountPct / 100);
        }
        await db.SaveChangesAsync();
        TempData["Success"] = "Line price updated.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnGetDownloadExcelAsync(int id)
    {
        var q = await db.SalesQuotations.Include(q => q.Lines).FirstOrDefaultAsync(q => q.QuotationId == id);
        if (q is null) return NotFound();
        await LoadPriceCalcDataAsync(q.TenantId);
        var bytes = SalesExcelExporter.QuotationExcel(q, env.WebRootPath, CalcConfig,
            CalcMaterials.AsReadOnly(), CalcLaborRates.AsReadOnly());
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{q.QuotationNo}.xlsx");
    }

    public async Task<IActionResult> OnGetDownloadPdfAsync(int id)
    {
        var q = await db.SalesQuotations.Include(q => q.Lines).FirstOrDefaultAsync(q => q.QuotationId == id);
        if (q is null) return NotFound();
        var bytes = pdf.QuotationPdf(q);
        return File(bytes, "application/pdf", $"{q.QuotationNo}.pdf");
    }

    public async Task<IActionResult> OnPostAcceptAsync(int id) => await ChangeStatus(id, "Accepted");
    public async Task<IActionResult> OnPostRejectAsync(int id) => await ChangeStatus(id, "Rejected");

    private async Task<IActionResult> ChangeStatus(int id, string status)
    {
        if (await db.PIQuotations.AnyAsync(piq => piq.QuotationId == id))
        {
            TempData["Error"] = "This quotation is locked.";
            return RedirectToPage(new { id });
        }
        var q = await db.SalesQuotations.FindAsync(id);
        if (q is null) return NotFound();
        q.Status = status;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Quotation {status.ToLower()}.";
        return RedirectToPage(new { id });
    }

    private async Task LoadPriceCalcDataAsync(Guid? tenantId)
    {
        if (tenantId is null) return;
        CalcConfig    = await db.PriceCalcConfigs.FirstOrDefaultAsync(c => c.TenantId == tenantId.Value);
        CalcMaterials = await db.PriceCalcMaterials
            .Where(m => m.TenantId == tenantId.Value && m.IsActive)
            .OrderBy(m => m.SortOrder).ToListAsync();
        CalcLaborRates = await db.PriceCalcLaborRates
            .Where(r => r.TenantId == tenantId.Value).ToListAsync();
        StoneRates = await db.StoneCalcRates
            .Where(r => r.TenantId == tenantId.Value && r.IsActive)
            .OrderBy(r => r.StoneName).ThenBy(r => r.StoneSizeMM).ToListAsync();
        ChainRates = await db.ChainCalcRates
            .Where(r => r.TenantId == tenantId.Value && r.IsActive)
            .OrderBy(r => r.ChainType).ThenBy(r => r.MaterialType).ToListAsync();
        FindingsRates = await db.FindingsCalcRates
            .Where(r => r.TenantId == tenantId.Value && r.IsActive)
            .OrderBy(r => r.FindingsType).ToListAsync();
    }

    private async Task LoadInquiryAssets(int? inquiryId)
    {
        if (inquiryId is null) return;
        InquiryImages = await db.SalesInquiryImages
            .Where(img => img.InquiryId == inquiryId.Value)
            .OrderBy(img => img.SpecId).ThenBy(img => img.ImageId)
            .ToListAsync();
        InquirySpecs = await db.SalesInquirySpecs
            .Where(s => s.InquiryId == inquiryId.Value)
            .OrderBy(s => s.Sequence)
            .ToListAsync();
    }
}
