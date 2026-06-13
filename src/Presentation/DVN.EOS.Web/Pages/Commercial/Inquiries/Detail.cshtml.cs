using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SysIO = global::System.IO;

namespace DVN.EOS.Web.Pages.Commercial.Inquiries;

[Authorize]
public class InquiryDetailModel(EosDbContext db, IWebHostEnvironment env) : PageModel
{
    public SalesInquiry? Inquiry { get; private set; }
    public List<SalesQuotation> Quotations { get; private set; } = new();
    public List<SalesInquiryImage> Images { get; private set; } = new();

    public async Task OnGetAsync(int id)
    {
        Inquiry = await db.SalesInquiries
            .Include(i => i.Specs)
            .FirstOrDefaultAsync(i => i.InquiryId == id);

        if (Inquiry is not null)
        {
            Quotations = await db.SalesQuotations
                .Where(q => q.InquiryId == id)
                .OrderByDescending(q => q.CreatedAt)
                .ToListAsync();

            Images = await db.SalesInquiryImages
                .Where(img => img.InquiryId == id)
                .OrderBy(img => img.ImageId)
                .ToListAsync();
        }
    }

    public async Task<IActionResult> OnPostUploadAsync(int id, int? specId, List<IFormFile> Images)
    {
        var inquiry = await db.SalesInquiries.FindAsync(id);
        if (inquiry is null) return NotFound();

        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "image/jpeg", "image/png", "image/webp", "application/pdf" };

        var webRoot = env.WebRootPath ?? SysIO.Path.Combine(env.ContentRootPath, "wwwroot");
        var folder = SysIO.Path.Combine(webRoot, "uploads", "inquiries", id.ToString());
        SysIO.Directory.CreateDirectory(folder);

        int saved = 0;
        foreach (var file in Images.Take(10))
        {
            if (file.Length == 0 || file.Length > 5 * 1024 * 1024) continue;
            if (!allowed.Contains(file.ContentType)) continue;

            var ext = SysIO.Path.GetExtension(file.FileName);
            var stored = $"{Guid.NewGuid():N}{ext}";
            var fullPath = SysIO.Path.Combine(folder, stored);

            try
            {
                await using var fs = SysIO.File.Create(fullPath);
                await file.CopyToAsync(fs);
            }
            catch { continue; }

            db.SalesInquiryImages.Add(new SalesInquiryImage
            {
                InquiryId = id,
                SpecId = specId,
                FileName = SysIO.Path.GetFileName(file.FileName),
                StoredPath = $"uploads/inquiries/{id}/{stored}",
                ContentType = file.ContentType,
                FileSizeBytes = file.Length,
                UploadedAt = DateTimeOffset.UtcNow
            });
            saved++;
        }

        await db.SaveChangesAsync();
        TempData["Success"] = $"{saved} image(s) uploaded.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostDeleteImageAsync(int id, int imageId)
    {
        var img = await db.SalesInquiryImages.FindAsync(imageId);
        if (img is not null && img.InquiryId == id)
        {
            var webRoot2 = env.WebRootPath ?? SysIO.Path.Combine(env.ContentRootPath, "wwwroot");
            var fullPath = SysIO.Path.Combine(webRoot2, img.StoredPath.Replace('/', SysIO.Path.DirectorySeparatorChar));
            try { if (SysIO.File.Exists(fullPath)) SysIO.File.Delete(fullPath); } catch { }

            db.SalesInquiryImages.Remove(img);
            await db.SaveChangesAsync();
        }
        return RedirectToPage(new { id });
    }
}

