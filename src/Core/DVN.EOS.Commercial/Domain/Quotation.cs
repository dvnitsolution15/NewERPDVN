using DVN.EOS.Commercial.Domain.Events;
using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Commercial.Domain;

public class Quotation : AggregateRoot<Guid>
{
    private readonly List<QuotationLineItem> _lineItems = new();

    public string QuotationNumber { get; private set; } = default!;
    public Guid RFQId { get; private set; }
    public Guid CustomerId { get; private set; }
    public Guid? CostingVersionId { get; private set; }
    public DateOnly QuotationDate { get; private set; }
    public DateOnly ValidUntilDate { get; private set; }
    public decimal TotalValue { get; private set; }
    public string CurrencyCode { get; private set; } = default!;
    public string? PaymentTerms { get; private set; }
    public string? DeliveryTerms { get; private set; }
    public string? Notes { get; private set; }
    public QuotationStatus Status { get; private set; }
    public Guid? DocumentId { get; private set; }
    public UserId? SentBy { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }

    public IReadOnlyList<QuotationLineItem> LineItems => _lineItems.AsReadOnly();
    public bool IsExpired => DateOnly.FromDateTime(DateTime.UtcNow) > ValidUntilDate;

    private Quotation() { }

    public static Quotation Create(
        TenantId tenantId,
        string quotationNumber,
        Guid rfqId,
        Guid customerId,
        Guid? costingVersionId,
        DateOnly validUntilDate,
        string? paymentTerms,
        string? deliveryTerms,
        string? notes,
        IEnumerable<QuotationLineItem> lineItems,
        UserId createdBy)
    {
        var items = lineItems.ToList();
        var quotation = new Quotation
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            QuotationNumber = quotationNumber,
            RFQId = rfqId,
            CustomerId = customerId,
            CostingVersionId = costingVersionId,
            QuotationDate = DateOnly.FromDateTime(DateTime.UtcNow),
            ValidUntilDate = validUntilDate,
            PaymentTerms = paymentTerms,
            DeliveryTerms = deliveryTerms,
            Notes = notes,
            Status = QuotationStatus.Draft
        };

        quotation._lineItems.AddRange(items);
        quotation.TotalValue = items.Sum(li => li.TotalPrice);
        quotation.CurrencyCode = items.FirstOrDefault()?.CurrencyCode ?? "USD";
        quotation.SetCreated(createdBy);
        return quotation;
    }

    public void AttachDocument(Guid documentId, UserId updatedBy)
    {
        DocumentId = documentId;
        SetUpdated(updatedBy);
    }

    public void MarkSent(UserId sentBy)
    {
        if (DocumentId is null)
            throw new InvalidOperationException("Cannot send a quotation without a generated document.");
        Status = QuotationStatus.Sent;
        SentBy = sentBy;
        SentAt = DateTimeOffset.UtcNow;
        SetUpdated(sentBy);
        RaiseDomainEvent(new QuotationSentEvent(TenantId, Id, CustomerId));
    }

    public void Expire()
    {
        if (Status is QuotationStatus.Sent or QuotationStatus.Draft)
            Status = QuotationStatus.Expired;
    }
}

public enum QuotationStatus { Draft, Sent, Accepted, Rejected, Expired, Superseded }

public class QuotationLineItem : Entity<Guid>
{
    public Guid QuotationId { get; private set; }
    public Guid? DesignId { get; private set; }
    public string ProductDescription { get; private set; } = default!;
    public string? MetalSpec { get; private set; }
    public string? StoneSpec { get; private set; }
    public string? FinishType { get; private set; }
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal TotalPrice { get; private set; }
    public string CurrencyCode { get; private set; } = default!;
    public int? DeliveryDays { get; private set; }
    public int Sequence { get; private set; }

    private QuotationLineItem() { }

    public static QuotationLineItem Create(
        Guid quotationId,
        Guid? designId,
        string productDescription,
        string? metalSpec,
        string? stoneSpec,
        string? finishType,
        int quantity,
        decimal unitPrice,
        string currencyCode,
        int? deliveryDays,
        int sequence) =>
        new()
        {
            Id = Guid.NewGuid(),
            QuotationId = quotationId,
            DesignId = designId,
            ProductDescription = productDescription,
            MetalSpec = metalSpec,
            StoneSpec = stoneSpec,
            FinishType = finishType,
            Quantity = quantity,
            UnitPrice = unitPrice,
            TotalPrice = Math.Round(quantity * unitPrice, 4),
            CurrencyCode = currencyCode,
            DeliveryDays = deliveryDays,
            Sequence = sequence
        };
}
