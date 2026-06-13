using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace DVN.EOS.Web.Pages.Commercial.DVNProforma;

[Authorize]
public class CreatePIModel(EosDbContext db, SalesNumberService nums, IAuditService audit) : PageModel
{
    // Pre-selected quotation (from ?quotationId= query param)
    public SalesQuotation? PrimaryQuotation { get; private set; }
    // All available (non-locked, Draft/Accepted) quotations for the tenant
    public List<SalesQuotation> AvailableQuotations { get; private set; } = new();

    public async Task OnGetAsync(int? quotationId)
    {
        if (quotationId.HasValue)
            PrimaryQuotation = await db.SalesQuotations.Include(q => q.Lines)
                .FirstOrDefaultAsync(q => q.QuotationId == quotationId.Value);

        // Quotation IDs already linked to a PI (locked)
        var lockedIds = await db.PIQuotations.Select(piq => piq.QuotationId).Distinct().ToListAsync();

        AvailableQuotations = await db.SalesQuotations
            .Include(q => q.Lines)
            .Where(q => (q.Status == "Draft" || q.Status == "Accepted") && !lockedIds.Contains(q.QuotationId))
            .OrderByDescending(q => q.CreatedAt)
            .Take(30)
            .ToListAsync();

        // Ensure PrimaryQuotation appears in the list (even if already locked — show it greyed)
        if (PrimaryQuotation is not null && !AvailableQuotations.Any(q => q.QuotationId == PrimaryQuotation.QuotationId))
            AvailableQuotations.Insert(0, PrimaryQuotation);
    }

    public async Task<IActionResult> OnPostAsync(
        List<int> QuotationIds,
        string CustomerName, string? CustomerAddress, string? CustomerCity, string? CustomerCountry,
        DateOnly PIDate, DateOnly ExpiryDate, string? ExpectedDeliveryDate, decimal ExchangeRateINR,
        decimal ShippingUSD, decimal OtherUSD, decimal SubTotalUSD, decimal TotalPayableUSD,
        decimal? AdvancePct, string? PaymentTerms, string? ShippingTerms,
        string? PortOfLoading, string? PortOfDischarge, string? BankingDetails)
    {
        if (QuotationIds is null || QuotationIds.Count == 0)
        {
            TempData["Error"] = "Please select at least one quotation.";
            return RedirectToPage();
        }

        var userId   = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? Guid.Empty.ToString());
        var tenantId = Guid.Parse(User.FindFirst("tenant_id")?.Value ?? Guid.Empty.ToString());

        var quotations = await db.SalesQuotations
            .Include(q => q.Lines)
            .Where(q => QuotationIds.Contains(q.QuotationId))
            .OrderBy(q => q.QuotationId)
            .ToListAsync();

        var primary   = quotations.FirstOrDefault();
        var advanceAmt = AdvancePct.HasValue ? TotalPayableUSD * AdvancePct.Value / 100 : (decimal?)null;

        var pi = new SalesProformaInvoice
        {
            PINo            = await nums.NextPINoAsync(),
            TenantId        = tenantId,
            CustomerId      = primary?.CustomerId,
            CustomerName    = CustomerName,
            CustomerAddress = CustomerAddress,
            CustomerCity    = CustomerCity,
            CustomerCountry = CustomerCountry,
            DomainId        = primary?.DomainId ?? 1,
            PIDate          = PIDate,
            ExpiryDate      = ExpiryDate,
            ExpectedDeliveryDate = string.IsNullOrEmpty(ExpectedDeliveryDate) ? null : DateOnly.Parse(ExpectedDeliveryDate),
            ExchangeRateINR = ExchangeRateINR,
            SubTotalUSD     = SubTotalUSD,
            ShippingChargesUSD = ShippingUSD,
            OtherChargesUSD = OtherUSD,
            TotalPayableUSD = TotalPayableUSD,
            AdvanceRequiredPct = AdvancePct,
            AdvanceAmountUSD   = advanceAmt,
            BalanceDueUSD      = advanceAmt.HasValue ? TotalPayableUSD - advanceAmt.Value : TotalPayableUSD,
            PaymentTerms    = PaymentTerms,
            ShippingTerms   = ShippingTerms,
            PortOfLoading   = PortOfLoading,
            PortOfDischarge = PortOfDischarge,
            BankingDetails  = BankingDetails,
            Status          = "Draft",
            CreatedAt       = DateTimeOffset.UtcNow,
            CreatedBy       = userId
        };

        // Merge lines from all selected quotations (maintain global sequence)
        int seq = 1;
        foreach (var qt in quotations)
        {
            foreach (var l in qt.Lines.OrderBy(x => x.Sequence))
            {
                pi.Lines.Add(new SalesPILine
                {
                    DesignSKU          = l.DesignSKU,
                    DesignId           = l.DesignId,
                    Description        = l.Description,
                    MetalSpec          = l.MetalSpec,
                    StoneSpec          = l.StoneSpec,
                    Size               = l.Size,
                    Quantity           = l.Quantity,
                    Unit               = l.Unit,
                    TotalPcs           = l.TotalPcs,
                    NetWeightGrams     = l.NetWeightGrams,
                    PackingWeightGrams = l.NetWeightGrams > 0 ? 2m * l.TotalPcs : 0,
                    UnitPriceUSD       = l.UnitPriceUSD,
                    TotalPriceUSD      = l.TotalPriceUSD,
                    Sequence           = seq++
                });
            }
            // Junction record
            pi.Quotations.Add(new PIQuotation { QuotationId = qt.QuotationId });
            // Mark each quotation as Accepted
            qt.Status = "Accepted";
        }

        db.SalesProformaInvoices.Add(pi);
        await db.SaveChangesAsync();

        await audit.LogAsync(new AuditEntry(
            new TenantId(tenantId), "SalesProformaInvoice", pi.PIId.ToString(), "Created",
            new UserId(userId), HttpContext.Connection.RemoteIpAddress?.ToString(),
            null, new { pi.PINo, pi.CustomerName, pi.TotalPayableUSD,
                QuotationNos = string.Join(", ", quotations.Select(q => q.QuotationNo)) }));

        TempData["Success"] = $"Proforma Invoice {pi.PINo} created from {quotations.Count} quotation(s).";
        return RedirectToPage("Detail", new { id = pi.PIId });
    }
}
