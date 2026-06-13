using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using SysIO = global::System.IO;

namespace DVN.EOS.Web.Pages.Commercial.Inquiries;

[Authorize]
public class CreateInquiryModel(EosDbContext db, SalesNumberService nums, IWebHostEnvironment env) : PageModel
{
    public List<MasterCategory> Categories { get; private set; } = new();
    public List<MasterMetal> Metals { get; private set; } = new();
    public List<MasterMetalKarat> Karats { get; private set; } = new();
    public List<MasterMetalTone> Tones { get; private set; } = new();
    public List<MasterWebsiteDomain> Domains { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Categories = await db.MasterCategories.Where(c => c.IsActive).OrderBy(c => c.DisplayOrder).ToListAsync();
        Metals = await db.MasterMetals.Where(m => m.IsActive).ToListAsync();
        Karats = await db.MasterMetalKarats.Where(k => k.IsActive).ToListAsync();
        Tones = await db.MasterMetalTones.Where(t => t.IsActive).ToListAsync();
        Domains = await db.MasterWebsiteDomains.Where(d => d.IsActive).ToListAsync();
    }

    public async Task<IActionResult> OnPostAsync(
        string CustomerName, string? CustomerCompany, string? CustomerEmail, string? CustomerPhone,
        string Source, int DomainId, string? RequiredByDate, string? Notes,
        List<SpecInput> Specs)
    {
        if (string.IsNullOrWhiteSpace(CustomerName))
        { TempData["Error"] = "Customer name is required."; await OnGetAsync(); return Page(); }

        var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? Guid.Empty.ToString());
        var tenantId = Guid.Parse(User.FindFirst("tenant_id")?.Value ?? Guid.Empty.ToString());

        var inquiry = new SalesInquiry
        {
            InquiryNo = await nums.NextInquiryNoAsync(),
            TenantId = tenantId,
            CustomerName = CustomerName,
            CustomerCompany = CustomerCompany,
            CustomerEmail = CustomerEmail,
            CustomerPhone = CustomerPhone,
            Source = Source,
            DomainId = DomainId,
            RequiredByDate = string.IsNullOrEmpty(RequiredByDate) ? null : DateOnly.Parse(RequiredByDate),
            Notes = Notes,
            Status = "New",
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };

        int seq = 1;
        foreach (var s in Specs ?? new())
        {
            if (string.IsNullOrWhiteSpace(s.DesignSKU) && s.Quantity <= 0) continue;
            var totalPcs = s.Unit == "Dozen" ? s.Quantity * 12 : s.Quantity;
            inquiry.Specs.Add(new SalesInquirySpec
            {
                DesignSKU = s.DesignSKU ?? "",
                DesignTitle = s.DesignTitle,
                CategoryId = s.CategoryId,
                CategoryName = s.CategoryName ?? "",
                MetalId = s.MetalId,
                MetalName = s.MetalName ?? "",
                KaratId = s.KaratId,
                KaratName = s.KaratName ?? "",
                ToneId = s.ToneId,
                ToneName = s.ToneName ?? "",
                Size = s.Size,
                Quantity = s.Quantity,
                Unit = s.Unit ?? "Pcs",
                TotalPcs = totalPcs,
                TargetPricePerPcUSD = s.TargetPricePerPcUSD,
                SpecNotes = s.SpecNotes,
                Sequence = seq++
            });
        }

        db.SalesInquiries.Add(inquiry);
        await db.SaveChangesAsync();

        // Save per-spec images (files named SpecImages_0, SpecImages_1, …)
        var savedSpecs = inquiry.Specs.OrderBy(s => s.Sequence).ToList();
        for (int i = 0; i < savedSpecs.Count; i++)
        {
            var files = Request.Form.Files.GetFiles($"SpecImages_{i}");
            if (files.Count > 0)
                await SaveImagesAsync(inquiry.InquiryId, savedSpecs[i].SpecId, files.ToList());
        }

        TempData["Success"] = $"Inquiry {inquiry.InquiryNo} created.";
        return RedirectToPage("Detail", new { id = inquiry.InquiryId });
    }

    private async Task SaveImagesAsync(int inquiryId, int? specId, List<IFormFile> files)
    {
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "image/jpeg", "image/png", "image/webp", "application/pdf" };

        var webRoot = env.WebRootPath ?? SysIO.Path.Combine(env.ContentRootPath, "wwwroot");
        var folder = SysIO.Path.Combine(webRoot, "uploads", "inquiries", inquiryId.ToString());
        SysIO.Directory.CreateDirectory(folder);

        foreach (var file in files.Take(10))
        {
            if (file.Length == 0 || file.Length > 5 * 1024 * 1024) continue;
            if (!allowed.Contains(file.ContentType)) continue;

            var ext = SysIO.Path.GetExtension(file.FileName);
            var stored = $"{Guid.NewGuid():N}{ext}";
            var fullPath = SysIO.Path.Combine(folder, stored);

            await using var fs = SysIO.File.Create(fullPath);
            await file.CopyToAsync(fs);

            db.SalesInquiryImages.Add(new SalesInquiryImage
            {
                InquiryId = inquiryId,
                SpecId = specId,
                FileName = SysIO.Path.GetFileName(file.FileName),
                StoredPath = $"uploads/inquiries/{inquiryId}/{stored}",
                ContentType = file.ContentType,
                FileSizeBytes = file.Length,
                UploadedAt = DateTimeOffset.UtcNow
            });
        }

        await db.SaveChangesAsync();
    }

    public record SpecInput(string? DesignSKU, string? DesignTitle, int CategoryId, string? CategoryName,
        int MetalId, string? MetalName, int KaratId, string? KaratName, int ToneId, string? ToneName,
        string? Size, int Quantity, string? Unit, int TotalPcs, decimal? TargetPricePerPcUSD, string? SpecNotes);
}
