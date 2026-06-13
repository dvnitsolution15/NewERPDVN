using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using SysIO = global::System.IO;

namespace DVN.EOS.Web.Pages.Commercial.DVNQuotations;

[Authorize]
public class CreateQuotationModel(EosDbContext db, SalesNumberService nums, IAuditService audit, ICurrentUserService currentUser, IWebHostEnvironment env) : PageModel
{
    public SalesInquiry? Inquiry { get; private set; }
    public int? InquiryId { get; private set; }
    public SalesQuotation? EditQuotation { get; private set; }
    public List<MasterGrade> Grades { get; private set; } = new();
    public List<MasterWebsiteDomain> Domains { get; private set; } = new();

    // ── Price Calculator master data (for client-side design-based pricing) ─
    public PriceCalcConfig PriceCalcCfg { get; private set; } = new();
    public List<PriceCalcMaterial> PriceCalcMats { get; private set; } = new();
    public List<PriceCalcLaborRate> PriceCalcLabor { get; private set; } = new();

    // ── Stone / Chain / Findings master rate tables (for popup pickers) ─
    public List<StoneCalcRate> StoneRates { get; private set; } = new();
    public List<ChainCalcRate> ChainRates { get; private set; } = new();
    public List<FindingsCalcRate> FindingsRates { get; private set; } = new();
    public List<MasterStonePriceMaster> StoneMasterPrices { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(int? inquiryId, int? editId)
    {
        InquiryId = inquiryId;
        if (inquiryId.HasValue)
            Inquiry = await db.SalesInquiries.Include(i => i.Specs).FirstOrDefaultAsync(i => i.InquiryId == inquiryId.Value);

        if (editId.HasValue)
        {
            EditQuotation = await db.SalesQuotations.Include(q => q.Lines).FirstOrDefaultAsync(q => q.QuotationId == editId.Value);
            if (EditQuotation is null) return NotFound();

            var hasPI = await db.PIQuotations.AnyAsync(piq => piq.QuotationId == editId.Value);
            if (hasPI)
            {
                TempData["Error"] = "This quotation can no longer be edited — a Proforma Invoice has already been created from it.";
                return RedirectToPage("Detail", new { id = editId.Value });
            }
        }

        Grades = await db.MasterGrades.Where(g => g.IsActive).OrderBy(g => g.DisplayOrder).ToListAsync();
        Domains = await db.MasterWebsiteDomains.Where(d => d.IsActive).ToListAsync();

        var tenantId = currentUser.TenantId.Value;
        PriceCalcCfg   = await db.PriceCalcConfigs.FirstOrDefaultAsync(c => c.TenantId == tenantId) ?? new PriceCalcConfig();
        PriceCalcMats  = await db.PriceCalcMaterials.Where(m => m.TenantId == tenantId && m.IsActive).OrderBy(m => m.SortOrder).ToListAsync();
        PriceCalcLabor = await db.PriceCalcLaborRates.Where(r => r.TenantId == tenantId).ToListAsync();

        StoneRates    = await db.StoneCalcRates.Where(r => r.TenantId == tenantId && r.IsActive).OrderBy(r => r.StoneName).ToListAsync();
        ChainRates    = await db.ChainCalcRates.Where(r => r.TenantId == tenantId && r.IsActive).OrderBy(r => r.ChainType).ToListAsync();
        FindingsRates = await db.FindingsCalcRates.Where(r => r.TenantId == tenantId && r.IsActive).OrderBy(r => r.FindingsType).ToListAsync();
        StoneMasterPrices = await db.MasterStonePrices
            .Include(p => p.Stone).Include(p => p.Shape).Include(p => p.Size).Include(p => p.Color).Include(p => p.Clarity)
            .Where(p => p.IsActive).OrderBy(p => p.Stone!.StoneName).ToListAsync();
        return Page();
    }

    // ── Design Master search/picker (for "pull from design master" line items) ─
    public async Task<JsonResult> OnGetSearchDesignsAsync(string? q)
    {
        var query = db.DesignMasters
            .Include(d => d.Metals)
            .Include(d => d.Images)
            .Include(d => d.Stones)
            .Include(d => d.Findings)
            .Where(d => d.TenantId == currentUser.TenantId && d.Status == 5);

        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(d => d.SKUNumber.Contains(q) || (d.Title != null && d.Title.Contains(q)));

        var designs = await query.OrderByDescending(d => d.UpdatedAt).Take(15).ToListAsync();

        return new JsonResult(designs.Select(d => new
        {
            id       = d.Id,
            sku      = d.SKUNumber,
            title    = d.Title ?? d.CategoryName,
            category = d.CategoryName,
            weight   = d.WaxWeight,
            imageUrl = d.Images.OrderByDescending(i => i.IsMain).ThenBy(i => i.Sequence).Select(i => i.BlobUrl).FirstOrDefault(),
            metals   = d.Metals.OrderByDescending(m => m.IsDefault).ThenBy(m => m.Sequence)
                        .Select(m => new { metal = m.MetalName, karat = m.KaratName, tone = m.ToneName, isDefault = m.IsDefault }),
            stoneSpec = d.Stones.Any()
                ? string.Join(", ", d.Stones.OrderBy(s => s.Sequence)
                    .Select(s => $"{s.StoneName} {s.ShapeName} {s.SizeName} {s.ColorName} ×{s.Quantity:0.##}"))
                : null,
            hasStons  = d.Stones.Any(),
            hasFindings = d.Findings.Any(),
            findingSpec = d.Findings.Any()
                ? string.Join(", ", d.Findings.OrderBy(f => f.Sequence).Select(f => $"{f.FindingType} ×{f.Quantity:0.##}"))
                : null
        }));
    }

    // ── Upload an image for a manually-added "custom design" line item ─
    public async Task<JsonResult> OnPostUploadLineImageAsync(IFormFile file)
    {
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "image/jpeg", "image/png", "image/webp" };

        if (file is null || file.Length == 0 || file.Length > 5 * 1024 * 1024 || !allowed.Contains(file.ContentType))
            return new JsonResult(new { ok = false, message = "Image must be JPEG/PNG/WEBP and under 5 MB." });

        var webRoot = env.WebRootPath ?? SysIO.Path.Combine(env.ContentRootPath, "wwwroot");
        var folder = SysIO.Path.Combine(webRoot, "uploads", "quotations", "custom");
        SysIO.Directory.CreateDirectory(folder);

        var ext = SysIO.Path.GetExtension(file.FileName);
        var stored = $"{Guid.NewGuid():N}{ext}";
        await using (var fs = SysIO.File.Create(SysIO.Path.Combine(folder, stored)))
            await file.CopyToAsync(fs);

        return new JsonResult(new { ok = true, url = $"/uploads/quotations/custom/{stored}" });
    }

    public decimal GetCachedPrice(Guid? designId, int metalId, int karatId)
    {
        if (designId is null) return 0;
        var wp = db.MasterWebPrices
            .FirstOrDefault(p => p.DesignId == designId.Value && p.MetalId == metalId && p.KaratId == karatId && p.GradeId == 2 && p.IsActive);
        return wp?.FinalPriceUSD ?? 0;
    }

    public async Task<IActionResult> OnPostAsync(
        int? QuotationId, int? InquiryId, string CustomerName, string? CustomerEmail,
        int GradeId, int DomainId, DateOnly QuotationDate, DateOnly ValidUntilDate,
        decimal ExchangeRateINR, decimal DiscountPct, decimal SubTotalUSD, decimal TotalValueUSD,
        decimal SubTotalINR, decimal TotalValueINR,
        string? PaymentTerms, string? DeliveryTerms, string? Remarks,
        List<LineInput>? Lines)
    {
        var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? Guid.Empty.ToString());
        var tenantId = Guid.Parse(User.FindFirst("tenant_id")?.Value ?? Guid.Empty.ToString());

        SalesQuotation qt;
        bool isNew = !QuotationId.HasValue || QuotationId.Value <= 0;

        if (isNew)
        {
            qt = new SalesQuotation
            {
                QuotationNo = await nums.NextQuotationNoAsync(),
                TenantId = tenantId,
                Status = "Draft",
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId
            };
            db.SalesQuotations.Add(qt);
        }
        else
        {
            var existing = await db.SalesQuotations.Include(q => q.Lines).FirstOrDefaultAsync(q => q.QuotationId == QuotationId.Value);
            if (existing is null) return NotFound();

            var hasPI = await db.PIQuotations.AnyAsync(piq => piq.QuotationId == QuotationId.Value);
            if (hasPI)
            {
                TempData["Error"] = "This quotation can no longer be edited — a Proforma Invoice has already been created from it.";
                return RedirectToPage("Detail", new { id = QuotationId.Value });
            }

            qt = existing;
            db.SalesQuotationLines.RemoveRange(qt.Lines);
            qt.Lines.Clear();
        }

        qt.InquiryId = InquiryId;
        qt.CustomerName = CustomerName;
        qt.CustomerEmail = CustomerEmail;
        qt.GradeId = GradeId;
        qt.DomainId = DomainId;
        qt.QuotationDate = QuotationDate;
        qt.ValidUntilDate = ValidUntilDate;
        qt.ExchangeRateINR = ExchangeRateINR;
        qt.DiscountPct = DiscountPct;
        qt.SubTotalINR = SubTotalINR;
        qt.SubTotalUSD = SubTotalUSD;
        qt.TotalValueINR = TotalValueINR;
        qt.TotalValueUSD = TotalValueUSD;
        qt.PaymentTerms = PaymentTerms;
        qt.DeliveryTerms = DeliveryTerms;
        qt.Remarks = Remarks;

        int seq = 1;
        foreach (var l in Lines ?? new())
        {
            if (string.IsNullOrWhiteSpace(l.Description)) continue;
            qt.Lines.Add(new SalesQuotationLine
            {
                DesignSKU = l.DesignSKU ?? "",
                DesignId = l.DesignId,
                Description = l.Description,
                ImageUrl = l.ImageUrl,
                MetalSpec = l.MetalSpec ?? "",
                StoneSpec = l.StoneSpec,
                Size = l.Size,
                Quantity = l.Quantity,
                Unit = l.Unit ?? "Pcs",
                TotalPcs = l.TotalPcs,
                NetWeightGrams = l.NetWeightGrams,
                TotalWeightGrams = l.NetWeightGrams * l.TotalPcs,
                UnitPriceINR = l.UnitPriceINR,
                UnitPriceUSD = l.UnitPriceUSD,
                TotalPriceINR = l.TotalPriceINR,
                TotalPriceUSD = l.TotalPriceUSD,
                StoneCostUSD = l.StoneCostUSD,
                ChainCostUSD = l.ChainCostUSD,
                FindingsCostUSD = l.FindingsCostUSD,
                StoneDetails = l.StoneDetails,
                ChainDetails = l.ChainDetails,
                FindingsDetails = l.FindingsDetails,
                WebPriceId = null,
                GradeId = GradeId,
                Sequence = seq++
            });
        }

        await db.SaveChangesAsync();
        await audit.LogAsync(new AuditEntry(
            new TenantId(tenantId), "SalesQuotation", qt.QuotationId.ToString(), isNew ? "Created" : "Updated",
            new UserId(userId), HttpContext.Connection.RemoteIpAddress?.ToString(),
            null, new { qt.QuotationNo, qt.CustomerName, qt.TotalValueUSD }));

        if (isNew && InquiryId.HasValue)
        {
            var inq = await db.SalesInquiries.FindAsync(InquiryId.Value);
            if (inq is not null) { inq.Status = "Quoted"; await db.SaveChangesAsync(); }
        }

        TempData["Success"] = isNew ? $"Quotation {qt.QuotationNo} created." : $"Quotation {qt.QuotationNo} updated.";
        return RedirectToPage("Detail", new { id = qt.QuotationId });
    }

    public record LineInput(string? DesignSKU, Guid? DesignId, string? Description, string? ImageUrl, string? MetalSpec, string? StoneSpec,
        string? Size, int Quantity, string? Unit, int TotalPcs, decimal NetWeightGrams,
        decimal UnitPriceINR, decimal UnitPriceUSD, decimal TotalPriceUSD, decimal TotalPriceINR = 0,
        decimal StoneCostUSD = 0, decimal ChainCostUSD = 0, decimal FindingsCostUSD = 0, string? StoneDetails = null,
        string? ChainDetails = null, string? FindingsDetails = null);
}
