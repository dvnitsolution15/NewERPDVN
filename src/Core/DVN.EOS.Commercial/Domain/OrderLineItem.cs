using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Commercial.Domain;

public class OrderLineItem : Entity<Guid>
{
    public Guid OrderId { get; private set; }
    public Guid? PILineId { get; private set; }
    public Guid? DesignId { get; private set; }
    public string ProductDescription { get; private set; } = default!;
    public string? MetalSpec { get; private set; }
    public string? StoneSpec { get; private set; }
    public string? FinishType { get; private set; }
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal TotalPrice { get; private set; }
    public string CurrencyCode { get; private set; } = default!;
    public decimal? EstimatedCost { get; private set; }
    public decimal? ActualCost { get; private set; }
    public string? ProductionStatus { get; private set; }
    public int Sequence { get; private set; }

    private OrderLineItem() { }

    public static OrderLineItem Create(
        Guid orderId,
        Guid? piLineId,
        Guid? designId,
        string productDescription,
        string? metalSpec,
        string? stoneSpec,
        string? finishType,
        int quantity,
        decimal unitPrice,
        string currencyCode,
        decimal? estimatedCost,
        int sequence) =>
        new()
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            PILineId = piLineId,
            DesignId = designId,
            ProductDescription = productDescription,
            MetalSpec = metalSpec,
            StoneSpec = stoneSpec,
            FinishType = finishType,
            Quantity = quantity,
            UnitPrice = unitPrice,
            TotalPrice = Math.Round(quantity * unitPrice, 4),
            CurrencyCode = currencyCode,
            EstimatedCost = estimatedCost,
            Sequence = sequence
        };

    public void UpdateProductionStatus(string status) => ProductionStatus = status;
    public void UpdateActualCost(decimal actualCost) => ActualCost = actualCost;
}
