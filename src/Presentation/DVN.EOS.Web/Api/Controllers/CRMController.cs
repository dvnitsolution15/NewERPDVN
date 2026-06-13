using DVN.EOS.CustomerRelations.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Api.Controllers;

[Route("api/v1/crm")]
public class CRMController(
    EosDbContext db,
    ICurrentUserService currentUser,
    ISequenceGenerator sequences,
    INotificationService notifications) : BaseApiController
{
    // ── Customers ─────────────────────────────────────────────
    [HttpGet("customers")]
    [RequirePermission(PermissionCodes.CRM.CustomersView)]
    public async Task<IActionResult> GetCustomers(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null, [FromQuery] string? tier = null,
        CancellationToken ct = default)
    {
        var q = db.Customers.Where(c => c.TenantId == currentUser.TenantId && !c.IsDeleted);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(c => c.LegalName.Contains(search) || c.CustomerCode.Contains(search));
        if (!string.IsNullOrWhiteSpace(tier) && Enum.TryParse<CustomerTier>(tier, out var t))
            q = q.Where(c => c.Tier == t);

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(c => c.LegalName).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new
            {
                c.Id, c.CustomerCode, c.LegalName, c.TradeName, c.Tier, c.Country,
                c.CurrencyCode, c.CreditLimit, c.CreditBalance, c.IsOnCreditHold,
                c.NDASigned, c.NDAExpiryDate, c.AccountManagerId, c.Status
            }).ToListAsync(ct);

        return PagedOk(new PagedResult<object>(items.Cast<object>().ToList(), page, pageSize, total));
    }

    [HttpGet("customers/{id:guid}")]
    [RequirePermission(PermissionCodes.CRM.CustomersView)]
    public async Task<IActionResult> GetCustomer(Guid id, CancellationToken ct = default)
    {
        var c = await db.Customers.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId && !x.IsDeleted, ct);
        if (c is null) return ApiNotFound("Customer", id);
        return ApiOk(new {
            c.Id, c.CustomerCode, c.LegalName, c.TradeName, c.CustomerType, c.Tier, c.Country,
            c.CurrencyCode, c.PaymentTerms, c.CreditLimit, c.CreditBalance, c.IsOnCreditHold,
            c.CreditHoldReason, c.NDASigned, c.NDAExpiryDate, c.AccountManagerId, c.TaxId, c.Notes, c.Status,
            c.CreatedAt
        });
    }

    [HttpPost("customers")]
    [RequirePermission(PermissionCodes.CRM.CustomersCreate)]
    public async Task<IActionResult> CreateCustomer([FromBody] CreateCustomerRequest req, CancellationToken ct = default)
    {
        if (!Enum.TryParse<CustomerTier>(req.Tier ?? "Bronze", out var tier))
            tier = CustomerTier.Bronze;

        var code = await sequences.NextAsync(currentUser.TenantId, "CUST", ct);
        var customer = Customer.Create(currentUser.TenantId, code, req.LegalName,
            req.CurrencyCode ?? "USD", tier,
            req.AccountManagerId.HasValue ? new(req.AccountManagerId.Value) : null,
            currentUser.UserId);
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
        return ApiCreated(new { customer.Id, customer.CustomerCode, customer.LegalName });
    }

    [HttpPut("customers/{id:guid}")]
    [RequirePermission(PermissionCodes.CRM.CustomersEdit)]
    public async Task<IActionResult> UpdateCustomer(Guid id, [FromBody] UpdateCustomerRequest req, CancellationToken ct = default)
    {
        var c = await db.Customers.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId && !x.IsDeleted, ct);
        if (c is null) return ApiNotFound("Customer", id);
        await db.SaveChangesAsync(ct);
        return ApiOk(new { c.Id });
    }

    [HttpPost("customers/{id:guid}/credit/hold")]
    [RequirePermission(PermissionCodes.CRM.CustomersCreditManage)]
    public async Task<IActionResult> PlaceCreditHold(Guid id, [FromBody] ReasonRequest req, CancellationToken ct = default)
    {
        var c = await db.Customers.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId, ct);
        if (c is null) return ApiNotFound("Customer", id);
        c.PlaceCreditHold(req.Reason, currentUser.UserId);
        await db.SaveChangesAsync(ct);
        return ApiNoContent();
    }

    [HttpPost("customers/{id:guid}/credit/release")]
    [RequirePermission(PermissionCodes.CRM.CustomersCreditManage)]
    public async Task<IActionResult> ReleaseCreditHold(Guid id, CancellationToken ct = default)
    {
        var c = await db.Customers.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId, ct);
        if (c is null) return ApiNotFound("Customer", id);
        c.ReleaseCreditHold(currentUser.UserId);
        await db.SaveChangesAsync(ct);
        return ApiNoContent();
    }

    [HttpPost("customers/{id:guid}/credit/set")]
    [RequirePermission(PermissionCodes.CRM.CustomersCreditManage)]
    public async Task<IActionResult> SetCreditLimit(Guid id, [FromBody] SetCreditRequest req, CancellationToken ct = default)
    {
        var c = await db.Customers.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId, ct);
        if (c is null) return ApiNotFound("Customer", id);
        c.SetCreditLimit(req.Limit, currentUser.UserId);
        await db.SaveChangesAsync(ct);
        return ApiNoContent();
    }

    [HttpPost("customers/{id:guid}/tier/change")]
    [RequirePermission(PermissionCodes.CRM.CustomersTierManage)]
    public async Task<IActionResult> ChangeTier(Guid id, [FromBody] ChangeTierRequest req, CancellationToken ct = default)
    {
        var c = await db.Customers.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId, ct);
        if (c is null) return ApiNotFound("Customer", id);
        if (!Enum.TryParse<CustomerTier>(req.Tier, out var tier))
            return ApiBusinessError($"Invalid tier: {req.Tier}");
        c.ChangeTier(tier, currentUser.UserId);
        await db.SaveChangesAsync(ct);
        return ApiNoContent();
    }

    // ── Complaints ────────────────────────────────────────────
    [HttpGet("complaints")]
    [RequirePermission(PermissionCodes.CRM.ComplaintsView)]
    public async Task<IActionResult> GetComplaints(
        [FromQuery] string? status = null, [FromQuery] Guid? customerId = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
    {
        var q = db.Complaints.Where(c => c.TenantId == currentUser.TenantId && !c.IsDeleted);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(c => c.Status.ToString() == status);
        if (customerId.HasValue) q = q.Where(c => c.CustomerId == customerId.Value);

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(c => c.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new { c.Id, c.ComplaintNumber, c.CustomerId, c.OrderId, c.Source, c.ComplaintType, c.Status, c.AssignedTo, c.ResolutionType, c.CreatedAt })
            .ToListAsync(ct);

        return PagedOk(new PagedResult<object>(items.Cast<object>().ToList(), page, pageSize, total));
    }

    [HttpGet("complaints/{id:guid}")]
    [RequirePermission(PermissionCodes.CRM.ComplaintsView)]
    public async Task<IActionResult> GetComplaint(Guid id, CancellationToken ct = default)
    {
        var c = await db.Complaints.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId && !x.IsDeleted, ct);
        if (c is null) return ApiNotFound("Complaint", id);
        return ApiOk(new { c.Id, c.ComplaintNumber, c.CustomerId, c.OrderId, c.Source, c.ComplaintType, c.Description, c.Status, c.AssignedTo, c.ResolutionType, c.ResolutionNotes, c.ResolvedBy, c.ResolvedAt, c.CreatedAt });
    }

    [HttpPost("complaints")]
    [RequirePermission(PermissionCodes.CRM.ComplaintsCreate)]
    public async Task<IActionResult> CreateComplaint([FromBody] CreateComplaintRequest req, CancellationToken ct = default)
    {
        var number = await sequences.NextAsync(currentUser.TenantId, "CMP", ct);
        var complaint = Complaint.Create(currentUser.TenantId, number, req.CustomerId, req.OrderId,
            req.Source ?? "Internal", req.ComplaintType, req.Description, currentUser.UserId);
        db.Complaints.Add(complaint);
        await db.SaveChangesAsync(ct);

        await notifications.SendAsync(new NotificationRequest(
            currentUser.TenantId, "COMPLAINT_REGISTERED", null, null,
            new() { ["ComplaintNumber"] = number, ["Type"] = req.ComplaintType },
            ["InApp"]), ct);

        return ApiCreated(new { complaint.Id, complaint.ComplaintNumber });
    }

    [HttpPost("complaints/{id:guid}/assign")]
    [RequirePermission(PermissionCodes.CRM.ComplaintsAssign)]
    public async Task<IActionResult> AssignComplaint(Guid id, [FromBody] AssignRequest req, CancellationToken ct = default)
    {
        var c = await db.Complaints.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId, ct);
        if (c is null) return ApiNotFound("Complaint", id);
        c.Assign(new(req.AssignedTo), currentUser.UserId);
        await db.SaveChangesAsync(ct);
        return ApiNoContent();
    }

    [HttpPost("complaints/{id:guid}/resolve")]
    [RequirePermission(PermissionCodes.CRM.ComplaintsResolve)]
    public async Task<IActionResult> ResolveComplaint(Guid id, [FromBody] ResolveComplaintRequest req, CancellationToken ct = default)
    {
        var c = await db.Complaints.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId, ct);
        if (c is null) return ApiNotFound("Complaint", id);
        c.Resolve(req.ResolutionType, req.Notes, currentUser.UserId);
        await db.SaveChangesAsync(ct);

        await notifications.SendAsync(new NotificationRequest(
            currentUser.TenantId, "COMPLAINT_RESOLVED", null, null,
            new() { ["ComplaintNumber"] = c.ComplaintNumber, ["ResolutionType"] = req.ResolutionType },
            ["InApp"]), ct);

        return ApiNoContent();
    }
}

// ── Request DTOs ─────────────────────────────────────────────
public record CreateCustomerRequest(string LegalName, string? TradeName, string? CurrencyCode, string? Tier, Guid? AccountManagerId, string? Country, string? PaymentTerms);
public record UpdateCustomerRequest(string LegalName, string? TradeName, string? Country, string? PaymentTerms, string? Notes);
public record ReasonRequest(string Reason);
public record SetCreditRequest(decimal Limit);
public record ChangeTierRequest(string Tier);
public record CreateComplaintRequest(Guid CustomerId, Guid? OrderId, string ComplaintType, string Description, string? Source);
public record ResolveComplaintRequest(string ResolutionType, string Notes);
public record AssignRequest(Guid AssignedTo);
