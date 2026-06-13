using DVN.EOS.Finance.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Api.Controllers;

[Route("api/v1/finance")]
public class FinanceController(
    EosDbContext db,
    ICurrentUserService currentUser,
    ISequenceGenerator sequences) : BaseApiController
{
    // ── Customer Invoices ─────────────────────────────────────
    [HttpGet("invoices")]
    [RequirePermission(PermissionCodes.Finance.InvoicesView)]
    public async Task<IActionResult> GetInvoices(
        [FromQuery] string? status = null, [FromQuery] Guid? customerId = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
    {
        var q = db.CustomerInvoices.Where(i => i.TenantId == currentUser.TenantId && !i.IsDeleted);
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<InvoiceStatus>(status, out var s))
            q = q.Where(i => i.Status == s);
        if (customerId.HasValue) q = q.Where(i => i.CustomerId == customerId.Value);

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(i => i.InvoiceDate)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(i => new { i.Id, i.InvoiceNumber, i.CustomerId, i.InvoiceDate, i.DueDate, i.TotalAmount, i.PaidAmount, Outstanding = i.TotalAmount - i.PaidAmount, i.CurrencyCode, i.Status })
            .ToListAsync(ct);

        return PagedOk(new PagedResult<object>(items.Cast<object>().ToList(), page, pageSize, total));
    }

    [HttpGet("invoices/{id:guid}")]
    [RequirePermission(PermissionCodes.Finance.InvoicesView)]
    public async Task<IActionResult> GetInvoice(Guid id, CancellationToken ct = default)
    {
        var inv = await db.CustomerInvoices.FirstOrDefaultAsync(i => i.Id == id && i.TenantId == currentUser.TenantId && !i.IsDeleted, ct);
        if (inv is null) return ApiNotFound("Invoice", id);
        return ApiOk(new { inv.Id, inv.InvoiceNumber, inv.CustomerId, inv.OrderId, inv.InvoiceDate, inv.DueDate, inv.SubtotalAmount, inv.TaxAmount, inv.TotalAmount, inv.PaidAmount, Outstanding = inv.OutstandingAmount, inv.CurrencyCode, inv.PaymentTerms, inv.Status, inv.JournalId, inv.CreatedAt });
    }

    [HttpPost("invoices/{id:guid}/approve")]
    [RequirePermission(PermissionCodes.Finance.InvoicesApprove)]
    public async Task<IActionResult> ApproveInvoice(Guid id, CancellationToken ct = default)
    {
        var inv = await db.CustomerInvoices.FirstOrDefaultAsync(i => i.Id == id && i.TenantId == currentUser.TenantId, ct);
        if (inv is null) return ApiNotFound("Invoice", id);
        if (inv.Status != InvoiceStatus.Draft) return ApiConflict("Only Draft invoices can be approved.");
        inv.Post(Guid.NewGuid(), currentUser.UserId);
        await db.SaveChangesAsync(ct);
        return ApiOk(new { inv.Id, inv.Status });
    }

    [HttpPost("invoices/{id:guid}/payments")]
    [RequirePermission(PermissionCodes.Finance.PaymentsRecord)]
    public async Task<IActionResult> RecordPayment(Guid id, [FromBody] RecordPaymentRequest req, CancellationToken ct = default)
    {
        var inv = await db.CustomerInvoices.FirstOrDefaultAsync(i => i.Id == id && i.TenantId == currentUser.TenantId, ct);
        if (inv is null) return ApiNotFound("Invoice", id);
        if (req.Amount <= 0) return ApiBusinessError("Payment amount must be positive.");
        inv.RecordPayment(req.Amount, currentUser.UserId);
        await db.SaveChangesAsync(ct);
        return ApiOk(new { inv.Id, inv.Status, inv.PaidAmount, Outstanding = inv.OutstandingAmount });
    }

    [HttpGet("ar/aging")]
    [RequirePermission(PermissionCodes.Finance.ARView)]
    public async Task<IActionResult> GetARAgingReport(CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var invoices = await db.CustomerInvoices
            .Where(i => i.TenantId == currentUser.TenantId &&
                       i.Status != InvoiceStatus.Paid && i.Status != InvoiceStatus.Reversed &&
                       !i.IsDeleted)
            .ToListAsync(ct);

        var aging = new
        {
            Current = invoices.Where(i => (today.DayNumber - i.DueDate.DayNumber) <= 0).Sum(i => i.OutstandingAmount),
            Days1to30 = invoices.Where(i => (today.DayNumber - i.DueDate.DayNumber) is > 0 and <= 30).Sum(i => i.OutstandingAmount),
            Days31to60 = invoices.Where(i => (today.DayNumber - i.DueDate.DayNumber) is > 30 and <= 60).Sum(i => i.OutstandingAmount),
            Days61to90 = invoices.Where(i => (today.DayNumber - i.DueDate.DayNumber) is > 60 and <= 90).Sum(i => i.OutstandingAmount),
            Over90Days = invoices.Where(i => (today.DayNumber - i.DueDate.DayNumber) > 90).Sum(i => i.OutstandingAmount),
            TotalOutstanding = invoices.Sum(i => i.OutstandingAmount),
            InvoiceCount = invoices.Count
        };
        return ApiOk(aging);
    }

    // ── Gold Loans ────────────────────────────────────────────
    [HttpGet("gold-loans")]
    [RequirePermission(PermissionCodes.Finance.GoldLoansView)]
    public async Task<IActionResult> GetGoldLoans(CancellationToken ct = default)
    {
        var loans = await db.GoldLoans
            .Where(l => l.TenantId == currentUser.TenantId && !l.IsDeleted)
            .OrderByDescending(l => l.LoanDate)
            .Select(l => new { l.Id, l.LoanReference, l.LenderName, l.MetalType, l.Karat, l.WeightBorrowedGrams, l.LoanDate, l.InterestRatePct, l.Status, l.OutstandingWeightGrams, l.InterestPaid })
            .ToListAsync(ct);
        return ApiOk(loans);
    }

    [HttpPost("gold-loans")]
    [RequirePermission(PermissionCodes.Finance.GoldLoansManage)]
    public async Task<IActionResult> CreateGoldLoan([FromBody] CreateGoldLoanRequest req, CancellationToken ct = default)
    {
        var loan = GoldLoan.Create(currentUser.TenantId, req.Reference, req.LenderName,
            req.MetalType, req.Karat, req.WeightGrams, req.LoanDate, req.InterestRatePct, currentUser.UserId);
        db.GoldLoans.Add(loan);
        await db.SaveChangesAsync(ct);
        return ApiCreated(new { loan.Id, loan.LoanReference, loan.Status });
    }

    [HttpPost("gold-loans/{id:guid}/repayments")]
    [RequirePermission(PermissionCodes.Finance.GoldLoansManage)]
    public async Task<IActionResult> RecordGoldLoanRepayment(Guid id, [FromBody] GoldLoanRepaymentRequest req, CancellationToken ct = default)
    {
        var loan = await db.GoldLoans.FirstOrDefaultAsync(l => l.Id == id && l.TenantId == currentUser.TenantId, ct);
        if (loan is null) return ApiNotFound("GoldLoan", id);
        loan.RecordRepayment(req.WeightRepaidGrams, req.InterestAmount, currentUser.UserId);
        await db.SaveChangesAsync(ct);
        return ApiOk(new { loan.Id, loan.Status, loan.OutstandingWeightGrams });
    }

    // ── Financial Reports ──────────────────────────────────────
    [HttpGet("reports/customer-profitability")]
    [RequirePermission(PermissionCodes.Finance.ReportsView)]
    public async Task<IActionResult> GetCustomerProfitability(
        [FromQuery] DateOnly? fromDate = null, [FromQuery] DateOnly? toDate = null,
        CancellationToken ct = default)
    {
        var from = fromDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-12));
        var to = toDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var data = await db.SalesOrders
            .Where(o => o.TenantId == currentUser.TenantId && !o.IsDeleted &&
                       o.OrderDate >= from && o.OrderDate <= to)
            .GroupBy(o => o.CustomerId)
            .Select(g => new
            {
                CustomerId = g.Key,
                TotalRevenue = g.Sum(o => o.TotalValue),
                TotalLandedCost = g.Sum(o => o.TotalLandedCost),
                OrderCount = g.Count(),
                AvgOrderValue = g.Average(o => o.TotalValue)
            })
            .OrderByDescending(x => x.TotalRevenue)
            .Take(50).ToListAsync(ct);

        return ApiOk(data);
    }
}

public record RecordPaymentRequest(decimal Amount, string? Reference);
public record CreateGoldLoanRequest(string Reference, string LenderName, string MetalType, decimal Karat, decimal WeightGrams, DateOnly LoanDate, decimal InterestRatePct);
public record GoldLoanRepaymentRequest(decimal WeightRepaidGrams, decimal InterestAmount);
