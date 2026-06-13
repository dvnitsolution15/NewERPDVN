using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Shipping.Domain;

public enum ShipmentStatus
{
    Created, DocumentsGenerated, Booked, Collected, InTransit,
    CustomsHold, OutForDelivery, Delivered, Exception, Cancelled, Closed
}

public class Shipment : AggregateRoot<Guid>
{
    public string ShipmentNumber { get; private set; } = default!;
    public Guid CustomerId { get; private set; }
    public string? CarrierCode { get; private set; }
    public string? ServiceType { get; private set; }
    public string? TrackingNumber { get; private set; }
    public decimal DeclaredValue { get; private set; }
    public string DeclaredCurrency { get; private set; } = "USD";
    public decimal TotalWeightKg { get; private set; }
    public ShipmentStatus Status { get; private set; }
    public DateTimeOffset? BookedAt { get; private set; }
    public DateTimeOffset? DispatchedAt { get; private set; }
    public DateTimeOffset? DeliveredAt { get; private set; }
    public string? DeliverySignedBy { get; private set; }

    // Landed cost
    public decimal FreightPaid { get; private set; }
    public decimal InsurancePaid { get; private set; }
    public decimal DutyPaid { get; private set; }
    public decimal BrokeragePaid { get; private set; }
    public bool IsLandedCostFinalized { get; private set; }

    private Shipment() { }

    public static Shipment Create(TenantId tenantId, string number, Guid customerId, decimal declaredValue, string currency, UserId createdBy)
    {
        var s = new Shipment
        {
            Id = Guid.NewGuid(), TenantId = tenantId, ShipmentNumber = number,
            CustomerId = customerId, DeclaredValue = declaredValue, DeclaredCurrency = currency,
            Status = ShipmentStatus.Created
        };
        s.SetCreated(createdBy);
        return s;
    }

    public void Book(string carrierCode, string serviceType, string trackingNumber, UserId bookedBy)
    {
        CarrierCode = carrierCode; ServiceType = serviceType; TrackingNumber = trackingNumber;
        Status = ShipmentStatus.Booked; BookedAt = DateTimeOffset.UtcNow; SetUpdated(bookedBy);
    }

    public void MarkDelivered(string? signedBy, UserId updatedBy)
    {
        Status = ShipmentStatus.Delivered; DeliveredAt = DateTimeOffset.UtcNow;
        DeliverySignedBy = signedBy; SetUpdated(updatedBy);
    }

    public void FinalizeLandedCost(decimal freight, decimal insurance, decimal duty, decimal brokerage, decimal other, UserId finalizedBy)
    {
        FreightPaid = freight; InsurancePaid = insurance; DutyPaid = duty; BrokeragePaid = brokerage;
        IsLandedCostFinalized = true; Status = ShipmentStatus.Closed; SetUpdated(finalizedBy);
    }
}
