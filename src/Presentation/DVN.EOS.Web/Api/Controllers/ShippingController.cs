using DVN.EOS.Shipping.Domain;
using DVN.EOS.SharedKernel.Application;
using DVN.EOS.SharedKernel.Constants;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Api.Controllers;

[Route("api/v1/shipping")]
public class ShippingController(
    EosDbContext db,
    ICurrentUserService currentUser,
    ISequenceGenerator sequences,
    INotificationService notifications) : BaseApiController
{
    [HttpGet("shipments")]
    [RequirePermission(PermissionCodes.Shipping.ShipmentsView)]
    public async Task<IActionResult> GetShipments(
        [FromQuery] string? status = null, [FromQuery] string? search = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
    {
        var q = db.Shipments.Where(s => s.TenantId == currentUser.TenantId && !s.IsDeleted);
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ShipmentStatus>(status, out var s2))
            q = q.Where(x => x.Status == s2);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(x => x.ShipmentNumber.Contains(search) || (x.TrackingNumber != null && x.TrackingNumber.Contains(search)));

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.ShipmentNumber, x.CustomerId, x.CarrierCode, x.TrackingNumber, x.DeclaredValue, x.DeclaredCurrency, x.TotalWeightKg, x.Status, x.DispatchedAt, x.DeliveredAt })
            .ToListAsync(ct);

        return PagedOk(new PagedResult<object>(items.Cast<object>().ToList(), page, pageSize, total));
    }

    [HttpGet("shipments/{id:guid}")]
    [RequirePermission(PermissionCodes.Shipping.ShipmentsView)]
    public async Task<IActionResult> GetShipment(Guid id, CancellationToken ct = default)
    {
        var s = await db.Shipments.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId && !x.IsDeleted, ct);
        if (s is null) return ApiNotFound("Shipment", id);
        return ApiOk(new { s.Id, s.ShipmentNumber, s.CustomerId, s.CarrierCode, s.ServiceType, s.TrackingNumber, s.DeclaredValue, s.DeclaredCurrency, s.TotalWeightKg, s.Status, s.BookedAt, s.DispatchedAt, s.DeliveredAt, s.DeliverySignedBy, s.FreightPaid, s.InsurancePaid, s.DutyPaid, s.BrokeragePaid, s.IsLandedCostFinalized, s.CreatedAt });
    }

    [HttpPost("shipments")]
    [RequirePermission(PermissionCodes.Shipping.ShipmentsCreate)]
    public async Task<IActionResult> CreateShipment([FromBody] CreateShipmentRequest req, CancellationToken ct = default)
    {
        var number = await sequences.NextAsync(currentUser.TenantId, "SHP", ct);
        var shipment = Shipment.Create(currentUser.TenantId, number, req.CustomerId,
            req.DeclaredValue, req.DeclaredCurrency, currentUser.UserId);
        db.Shipments.Add(shipment);
        await db.SaveChangesAsync(ct);
        return ApiCreated(new { shipment.Id, shipment.ShipmentNumber });
    }

    [HttpPost("shipments/{id:guid}/book")]
    [RequirePermission(PermissionCodes.Shipping.ShipmentsBook)]
    public async Task<IActionResult> BookShipment(Guid id, [FromBody] BookShipmentRequest req, CancellationToken ct = default)
    {
        var s = await db.Shipments.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId, ct);
        if (s is null) return ApiNotFound("Shipment", id);
        try
        {
            s.Book(req.CarrierCode, req.ServiceType, req.TrackingNumber, currentUser.UserId);
        }
        catch (InvalidOperationException ex) { return ApiBusinessError(ex.Message); }

        await db.SaveChangesAsync(ct);

        await notifications.SendAsync(new NotificationRequest(
            currentUser.TenantId, "SHIPMENT_BOOKED", null, null,
            new() { ["ShipmentNumber"] = s.ShipmentNumber, ["Carrier"] = req.CarrierCode, ["TrackingNumber"] = req.TrackingNumber },
            ["InApp"]), ct);

        return ApiOk(new { s.Id, s.Status, s.TrackingNumber });
    }

    [HttpPost("shipments/{id:guid}/deliver")]
    [RequirePermission(PermissionCodes.Shipping.ShipmentsBook)]
    public async Task<IActionResult> MarkDelivered(Guid id, [FromBody] DeliverRequest req, CancellationToken ct = default)
    {
        var s = await db.Shipments.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId, ct);
        if (s is null) return ApiNotFound("Shipment", id);
        s.MarkDelivered(req.SignedBy, currentUser.UserId);
        await db.SaveChangesAsync(ct);

        await notifications.SendAsync(new NotificationRequest(
            currentUser.TenantId, "SHIPMENT_DELIVERED", null, null,
            new() { ["ShipmentNumber"] = s.ShipmentNumber },
            ["InApp"]), ct);

        return ApiOk(new { s.Id, s.Status, s.DeliveredAt });
    }

    [HttpPost("shipments/{id:guid}/landed-cost/finalize")]
    [RequirePermission(PermissionCodes.Shipping.LandedCostFinalize)]
    public async Task<IActionResult> FinalizeLandedCost(Guid id, [FromBody] FinalizeLandedCostRequest req, CancellationToken ct = default)
    {
        var s = await db.Shipments.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentUser.TenantId, ct);
        if (s is null) return ApiNotFound("Shipment", id);
        s.FinalizeLandedCost(req.Freight, req.Insurance, req.Duty, req.Brokerage, req.OtherCharges, currentUser.UserId);
        await db.SaveChangesAsync(ct);
        return ApiOk(new { s.Id, s.Status, TotalLandedCost = req.Freight + req.Insurance + req.Duty + req.Brokerage + req.OtherCharges });
    }

    [HttpGet("dashboard")]
    [RequirePermission(PermissionCodes.Shipping.ShipmentsView)]
    public async Task<IActionResult> GetDashboard(CancellationToken ct = default)
    {
        var stats = await db.Shipments
            .Where(s => s.TenantId == currentUser.TenantId && !s.IsDeleted)
            .GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
            .ToListAsync(ct);
        return ApiOk(stats);
    }
}

public record CreateShipmentRequest(Guid CustomerId, decimal DeclaredValue, string DeclaredCurrency);
public record BookShipmentRequest(string CarrierCode, string ServiceType, string TrackingNumber);
public record DeliverRequest(string? SignedBy);
public record FinalizeLandedCostRequest(decimal Freight, decimal Insurance, decimal Duty, decimal Brokerage, decimal OtherCharges);
