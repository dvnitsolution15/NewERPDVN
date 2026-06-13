using DVN.EOS.Commercial.Domain.Events;
using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Commercial.Domain;

public class ProformaInvoice : AggregateRoot<Guid>
{
    private readonly List<PILineItem> _lineItems = new();

    public string PINumber { get; private set; } = default!;
    public Guid QuotationId { get; private set; }
    public Guid CustomerId { get; private set; }
    public DateOnly PIDate { get; private set; }
    public DateOnly ExpiryDate { get; private set; }
    public decimal TotalValue { get; private set; }
    public string CurrencyCode { get; private set; } = default!;
    public string? PaymentTerms { get; private set; }
    public decimal? AdvanceRequired { get; private set; }
    public decimal? AdvancePct { get; private set; }
    public string? BankingDetails { get; private set; }
    public PIStatus Status { get; private set; }
    public Guid? DocumentId { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }
    public DateTimeOffset? AcceptedAt { get; private set; }
    public UserId? AcceptedBy { get; private set; }

    public IReadOnlyList<PILineItem> LineItems => _lineItems.AsReadOnly();
    public bool IsExpired => DateOnly.FromDateTime(DateTime.UtcNow) > ExpiryDate;

    private ProformaInvoice() { }

    public static ProformaInvoice Create(
        TenantId tenantId,
        string piNumber,
        Guid quotationId,
        Guid customerId,
        DateOnly expiryDate,
        string? paymentTerms,
        decimal? advanceRequired,
        decimal? advancePct,
        string? bankingDetails,
        IEnumerable<PILineItem> lineItems,
        UserId createdBy)
    {
        var items = lineItems.ToList();
        var pi = new ProformaInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            PINumber = piNumber,
            QuotationId = quotationId,
            CustomerId = customerId,
            PIDate = DateOnly.FromDateTime(DateTime.UtcNow),
            ExpiryDate = expiryDate,
            PaymentTerms = paymentTerms,
            AdvanceRequired = advanceRequired,
            AdvancePct = advancePct,
            BankingDetails = bankingDetails,
            Status = PIStatus.Pending
        };
        pi._lineItems.AddRange(items);
        pi.TotalValue = items.Sum(li => li.TotalPrice);
        pi.CurrencyCode = items.FirstOrDefault()?.CurrencyCode ?? "USD";
        pi.SetCreated(createdBy);
        return pi;
    }

    public void AttachDocument(Guid documentId, UserId updatedBy)
    {
        DocumentId = documentId;
        SetUpdated(updatedBy);
    }

    public void MarkSent(UserId sentBy)
    {
        SentAt = DateTimeOffset.UtcNow;
        SetUpdated(sentBy);
    }

    public void Accept(UserId acceptedBy)
    {
        if (IsExpired) throw new InvalidOperationException("Proforma Invoice has expired.");
        if (Status != PIStatus.Pending) throw new InvalidOperationException($"PI is in '{Status}' status.");
        Status = PIStatus.Accepted;
        AcceptedAt = DateTimeOffset.UtcNow;
        AcceptedBy = acceptedBy;
        SetUpdated(acceptedBy);
        RaiseDomainEvent(new ProformaInvoiceAcceptedEvent(TenantId, Id, CustomerId));
    }

    public void Expire()
    {
        if (Status == PIStatus.Pending) Status = PIStatus.Expired;
    }
}

public enum PIStatus { Pending, Accepted, Expired, Cancelled }

public class PILineItem : Entity<Guid>
{
    public Guid PIId { get; private set; }
    public Guid? QuotationLineId { get; private set; }
    public Guid? DesignId { get; private set; }
    public string ProductDescription { get; private set; } = default!;
    public string? MetalSpec { get; private set; }
    public string? StoneSpec { get; private set; }
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal TotalPrice { get; private set; }
    public string CurrencyCode { get; private set; } = default!;
    public int Sequence { get; private set; }

    private PILineItem() { }

    public static PILineItem Create(
        Guid piId,
        Guid? quotationLineId,
        Guid? designId,
        string description,
        string? metalSpec,
        string? stoneSpec,
        int quantity,
        decimal unitPrice,
        string currencyCode,
        int sequence) =>
        new()
        {
            Id = Guid.NewGuid(),
            PIId = piId,
            QuotationLineId = quotationLineId,
            DesignId = designId,
            ProductDescription = description,
            MetalSpec = metalSpec,
            StoneSpec = stoneSpec,
            Quantity = quantity,
            UnitPrice = unitPrice,
            TotalPrice = Math.Round(quantity * unitPrice, 4),
            CurrencyCode = currencyCode,
            Sequence = sequence
        };
}
