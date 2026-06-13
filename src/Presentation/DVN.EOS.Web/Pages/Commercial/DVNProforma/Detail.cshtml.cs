using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Commercial.DVNProforma;

[Authorize]
public class PIDetailModel(EosDbContext db) : PageModel
{
    public SalesProformaInvoice? PI { get; private set; }
    public List<SalesQuotation> LinkedQuotations { get; private set; } = new();
    public DvnOrder? ExistingOrder { get; private set; }
    public List<SalesInquiryImage> InquiryImages { get; private set; } = new();
    public List<SalesInquirySpec> InquirySpecs { get; private set; } = new();

    public async Task OnGetAsync(int id)
    {
        PI = await db.SalesProformaInvoices.Include(p => p.Lines).FirstOrDefaultAsync(p => p.PIId == id);
        if (PI is not null)
        {
            LinkedQuotations = await db.PIQuotations
                .Where(piq => piq.PIId == id)
                .Include(piq => piq.Quotation)
                .Select(piq => piq.Quotation)
                .ToListAsync();
            ExistingOrder = await db.DvnOrders.FirstOrDefaultAsync(o => o.PIId == id);
            var inquiryId = LinkedQuotations.Select(q => q.InquiryId).FirstOrDefault(id => id.HasValue);
            await LoadInquiryAssets(inquiryId);
        }
    }

    public async Task<IActionResult> OnGetDownloadExcelAsync(int id)
    {
        var pi = await db.SalesProformaInvoices.Include(p => p.Lines).FirstOrDefaultAsync(p => p.PIId == id);
        if (pi is null) return NotFound();
        var quotations = await db.PIQuotations
            .Where(piq => piq.PIId == id)
            .Include(piq => piq.Quotation)
            .Select(piq => piq.Quotation)
            .ToListAsync();
        var bytes = SalesExcelExporter.ProformaInvoiceExcel(pi, quotations);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{pi.PINo}.xlsx");
    }

    public async Task<IActionResult> OnPostAcceptAsync(int id) => await ChangeStatus(id, "Accepted");
    public async Task<IActionResult> OnPostCancelAsync(int id) => await ChangeStatus(id, "Cancelled");

    private async Task<IActionResult> ChangeStatus(int id, string status)
    {
        var p = await db.SalesProformaInvoices.FindAsync(id);
        if (p is null) return NotFound();
        p.Status = status;
        await db.SaveChangesAsync();
        TempData["Success"] = $"PI {status.ToLower()}.";
        return RedirectToPage(new { id });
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
