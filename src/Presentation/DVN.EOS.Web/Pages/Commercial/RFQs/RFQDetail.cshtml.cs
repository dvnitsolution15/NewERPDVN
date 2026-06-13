using DVN.EOS.Commercial.Application;
using DVN.EOS.Commercial.Application.Commands;
using DVN.EOS.Commercial.Application.DTOs;
using DVN.EOS.IAM.Application.DTOs;
using DVN.EOS.PLM.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.Web.Infrastructure.Masters;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Sales;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Pages.Commercial.RFQs;

[Authorize]
public class RFQDetailModel(
    IRFQRepository rfqRepo,
    IMediator mediator,
    EosDbContext db,
    ICurrentUserService currentUser,
    SalesNumberService nums) : PageModel
{
    public RFQDto? RFQ { get; private set; }
    public List<UserListItemDto> CostingUsers { get; private set; } = new();
    public List<NegotiationRoundData> NegotiationRounds { get; private set; } = new();
    public int? LinkedInquiryId { get; private set; }
    public string? LinkedInquiryNo { get; private set; }
    public List<MasterCategory> Categories { get; private set; } = new();

    public record NegotiationRoundData(int RoundNumber, decimal? DVNOfferedPrice, decimal? CustomerCounterPrice, DateTimeOffset NegotiatedAt);

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        RFQ = await rfqRepo.GetDetailAsync(id, currentUser.TenantId);
        if (RFQ is null) return NotFound();

        NegotiationRounds = await db.NegotiationRounds
            .Where(n => n.RFQId == id)
            .OrderBy(n => n.RoundNumber)
            .Select(n => new NegotiationRoundData(n.RoundNumber, n.DVNOfferedPrice, n.CustomerCounterPrice, n.NegotiatedAt))
            .ToListAsync();

        CostingUsers = await db.Users
            .Where(u => u.TenantId == currentUser.TenantId && u.IsActive && !u.IsDeleted)
            .Select(u => new UserListItemDto(u.Id, u.Email, u.FullName, u.Department, u.IsActive, u.MFAEnabled, u.LastLoginAt, 0))
            .Take(20).ToListAsync();

        var linked = await db.SalesInquiries
            .Where(i => i.RfqId == id)
            .Select(i => new { i.InquiryId, i.InquiryNo })
            .FirstOrDefaultAsync();
        LinkedInquiryId = linked?.InquiryId;
        LinkedInquiryNo = linked?.InquiryNo;

        Categories = await db.MasterCategories
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync();

        return Page();
    }

    public async Task<IActionResult> OnPostAssignAsync(Guid id, Guid assignedTo)
    {
        var result = await mediator.Send(new AssignRFQCommand(id, assignedTo));
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "RFQ assigned." : result.Error;
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostMarkNoBidAsync(Guid id)
    {
        var result = await mediator.Send(new MarkRFQLostCommand(id, "No Bid decision"));
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "Marked as No Bid." : result.Error;
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostMarkLostAsync(Guid id, string reason)
    {
        var result = await mediator.Send(new MarkRFQLostCommand(id, reason));
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "Marked as Lost." : result.Error;
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostRecordNegotiationAsync(Guid id, decimal dvnPrice, decimal? customerPrice)
    {
        var result = await mediator.Send(new RecordNegotiationCommand(id, dvnPrice, customerPrice, "USD", null, null));
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "Negotiation round recorded." : result.Error;
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostConvertToInquiryAsync(
        Guid id, string customerName, string source,
        decimal? weightGrams, bool createDesign, int? categoryId, string? notes)
    {
        var rfq = await rfqRepo.GetDetailAsync(id, currentUser.TenantId);
        if (rfq is null) return NotFound();

        // Guard: already converted
        var existing = await db.SalesInquiries
            .Where(i => i.RfqId == id)
            .Select(i => new { i.InquiryId, i.InquiryNo })
            .FirstOrDefaultAsync();
        if (existing is not null)
        {
            TempData["Info"] = $"RFQ already converted to Inquiry {existing.InquiryNo}.";
            return RedirectToPage("/Commercial/Inquiries/Detail", new { id = existing.InquiryId });
        }

        var userId = currentUser.UserId.Value;
        var tenantId = currentUser.TenantId.Value;

        // Auto-create design from RFQ specs
        Guid? designId = null;
        string designSku = "";
        decimal? waxWeight = null;

        if (weightGrams.HasValue && weightGrams > 0)
            waxWeight = Math.Round(weightGrams.Value * 0.089m, 4);

        if (createDesign && waxWeight.HasValue && categoryId.HasValue)
        {
            var cat = await db.MasterCategories.FindAsync(categoryId.Value);
            var firstSubcat = await db.MasterSubcategories
                .Where(s => s.CategoryId == categoryId.Value && s.IsActive)
                .OrderBy(s => s.DisplayOrder)
                .FirstOrDefaultAsync();

            if (cat is not null && firstSubcat is not null)
            {
                // SKU: ARFQ + 6-digit suffix from RFQ number digits
                var rfqDigits = new string(rfq.RFQNumber.Where(char.IsDigit).ToArray()).PadLeft(6, '0');
                if (rfqDigits.Length > 6) rfqDigits = rfqDigits[^6..];
                designSku = $"ARFQ{rfqDigits}";

                // Ensure uniqueness — append letter if collision
                if (await db.DesignMasters.AnyAsync(d => d.TenantId == currentUser.TenantId && d.SKUNumber == designSku && !d.IsDeleted))
                    designSku += "A";

                var design = DesignMaster.Create(
                    tenantId, designSku,
                    cat.CategoryId, cat.CategoryName,
                    firstSubcat.SubcategoryId, firstSubcat.SubcategoryName,
                    waxWeight.Value,
                    false, null,
                    null, null, null, null, null,
                    rfq.Title,
                    $"Auto-created from {rfq.RFQNumber}. {rfq.Description}",
                    "rfq-inbound",
                    userId);

                db.DesignMasters.Add(design);
                await db.SaveChangesAsync();
                designId = design.Id;
            }
        }

        // Create DVN Inquiry
        var inquiryNo = await nums.NextInquiryNoAsync();
        var name = !string.IsNullOrWhiteSpace(customerName) ? customerName.Trim()
                   : rfq.ProspectName ?? "Prospect";

        var inquiry = new SalesInquiry
        {
            InquiryNo = inquiryNo,
            TenantId = tenantId,
            CustomerName = name,
            Source = string.IsNullOrWhiteSpace(source) ? rfq.Source : source,
            DomainId = 1,
            Status = "New",
            RequiredByDate = rfq.RequiredByDate,
            Notes = string.IsNullOrWhiteSpace(notes) ? rfq.Description : notes,
            RfqId = id,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };

        // Add spec line from RFQ data
        inquiry.Specs.Add(new SalesInquirySpec
        {
            DesignSKU = designSku,
            DesignId = designId,
            DesignTitle = rfq.Title,
            CategoryName = rfq.ProductCategory ?? "",
            MetalName = "",
            KaratName = "",
            ToneName = "",
            Quantity = rfq.QuantityRequired ?? 1,
            Unit = "Pcs",
            TotalPcs = rfq.QuantityRequired ?? 1,
            TargetPricePerPcUSD = rfq.TargetPrice,
            SpecNotes = waxWeight.HasValue
                ? $"Raw weight: {weightGrams}g → WaxWeight: {waxWeight:F4}g"
                : null,
            Sequence = 1
        });

        db.SalesInquiries.Add(inquiry);
        await db.SaveChangesAsync();

        var msg = $"Inquiry {inquiryNo} created from {rfq.RFQNumber}.";
        if (!string.IsNullOrEmpty(designSku)) msg += $" Design {designSku} auto-created (Status: Draft).";
        TempData["Success"] = msg;
        return RedirectToPage("/Commercial/Inquiries/Detail", new { id = inquiry.InquiryId });
    }
}
