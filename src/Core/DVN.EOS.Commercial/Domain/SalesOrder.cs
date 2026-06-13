using DVN.EOS.Commercial.Domain.Events;
using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Commercial.Domain;

public class SalesOrder : AggregateRoot<Guid>
{
    private readonly List<OrderLineItem> _lineItems = new();
    private readonly List<OrderAmendment> _amendments = new();

    public string OrderNumber { get; private set; } = default!;
    public Guid PIId { get; private set; }
    public Guid CustomerId { get; private set; }
    public UserId? AccountManagerId { get; private set; }
    public DateOnly OrderDate { get; private set; }
    public DateOnly? RequestedDeliveryDate { get; private set; }
    public DateOnly? ConfirmedDeliveryDate { get; private set; }
    public DateOnly? ActualDeliveryDate { get; private set; }
    public decimal TotalValue { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal NetPayable { get; private set; }
    public string CurrencyCode { get; private set; } = default!;
    public string? PaymentTerms { get; private set; }
    public string? SpecialInstructions { get; private set; }
    public SalesOrderStatus Status { get; private set; }
    public Guid? ConfirmedDocumentId { get; private set; }
    public UserId? ConfirmedBy { get; private set; }
    public DateTimeOffset? ConfirmedAt { get; private set; }
    public string? CancellationReason { get; private set; }
    public UserId? CancelledBy { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }

    // Actual cost tracking
    public decimal ActualProductionCost { get; private set; }
    public decimal FreightCost { get; private set; }
    public decimal InsuranceCost { get; private set; }
    public decimal CustomsDuty { get; private set; }
    public decimal BrokerageFee { get; private set; }
    public decimal CommissionAmount { get; private set; }
    public decimal TotalLandedCost { get; private set; }
    public decimal? ActualGrossMarginPct { get; private set; }

    public IReadOnlyList<OrderLineItem> LineItems => _lineItems.AsReadOnly();
    public IReadOnlyList<OrderAmendment> Amendments => _amendments.AsReadOnly();

    private SalesOrder() { }

    public static SalesOrder Create(
        TenantId tenantId,
        string orderNumber,
        Guid piId,
        Guid customerId,
        UserId? accountManagerId,
        DateOnly? requestedDeliveryDate,
        string? paymentTerms,
        string? specialInstructions,
        IEnumerable<OrderLineItem> lineItems,
        decimal taxAmount,
        decimal discountAmount,
        UserId createdBy)
    {
        var items = lineItems.ToList();
        var subtotal = items.Sum(li => li.TotalPrice);

        var order = new SalesOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OrderNumber = orderNumber,
            PIId = piId,
            CustomerId = customerId,
            AccountManagerId = accountManagerId,
            OrderDate = DateOnly.FromDateTime(DateTime.UtcNow),
            RequestedDeliveryDate = requestedDeliveryDate,
            TaxAmount = taxAmount,
            DiscountAmount = discountAmount,
            NetPayable = Math.Round(subtotal + taxAmount - discountAmount, 4),
            PaymentTerms = paymentTerms,
            SpecialInstructions = specialInstructions,
            Status = SalesOrderStatus.Draft
        };

        order._lineItems.AddRange(items);
        order.TotalValue = subtotal;
        order.CurrencyCode = items.FirstOrDefault()?.CurrencyCode ?? "USD";
        order.SetCreated(createdBy);
        order.RaiseDomainEvent(new SalesOrderCreatedEvent(tenantId, order.Id, customerId, subtotal, order.CurrencyCode));
        return order;
    }

    public void Confirm(DateOnly confirmedDeliveryDate, Guid? confirmationDocId, UserId confirmedBy)
    {
        EnsureStatus(SalesOrderStatus.Draft);
        Status = SalesOrderStatus.Confirmed;
        ConfirmedDeliveryDate = confirmedDeliveryDate;
        ConfirmedDocumentId = confirmationDocId;
        ConfirmedBy = confirmedBy;
        ConfirmedAt = DateTimeOffset.UtcNow;
        SetUpdated(confirmedBy);
        RaiseDomainEvent(new SalesOrderConfirmedEvent(TenantId, Id, CustomerId, confirmedDeliveryDate));
    }

    public void StartProduction(UserId updatedBy)
    {
        EnsureStatus(SalesOrderStatus.Confirmed);
        Status = SalesOrderStatus.InProduction;
        SetUpdated(updatedBy);
    }

    public void MarkQCPassed(UserId updatedBy)
    {
        EnsureStatus(SalesOrderStatus.InProduction, SalesOrderStatus.QCInProgress);
        Status = SalesOrderStatus.QCPassed;
        SetUpdated(updatedBy);
    }

    public void MarkReadyForDispatch(UserId updatedBy)
    {
        EnsureStatus(SalesOrderStatus.QCPassed);
        Status = SalesOrderStatus.ReadyForDispatch;
        SetUpdated(updatedBy);
    }

    public void MarkDispatched(UserId updatedBy)
    {
        EnsureStatus(SalesOrderStatus.ReadyForDispatch);
        Status = SalesOrderStatus.Dispatched;
        SetUpdated(updatedBy);
    }

    public void MarkDelivered(DateOnly deliveredDate, UserId updatedBy)
    {
        EnsureStatus(SalesOrderStatus.Dispatched, SalesOrderStatus.PartiallyDelivered);
        Status = SalesOrderStatus.Delivered;
        ActualDeliveryDate = deliveredDate;
        SetUpdated(updatedBy);
        RaiseDomainEvent(new SalesOrderDeliveredEvent(TenantId, Id, CustomerId));
    }

    public OrderAmendment CreateAmendment(
        string amendmentType,
        string? fieldChanged,
        string? previousValue,
        string? newValue,
        string reason,
        UserId requestedBy)
    {
        if (Status is SalesOrderStatus.Delivered or SalesOrderStatus.Closed or SalesOrderStatus.Cancelled)
            throw new InvalidOperationException($"Cannot amend an order in '{Status}' status.");

        var amendmentNumber = _amendments.Count + 1;
        var amendment = OrderAmendment.Create(
            Id, TenantId, amendmentNumber, amendmentType,
            fieldChanged, previousValue, newValue, reason, requestedBy);
        _amendments.Add(amendment);
        SetUpdated(requestedBy);
        RaiseDomainEvent(new SalesOrderAmendedEvent(TenantId, Id, amendment.Id, amendmentType));
        return amendment;
    }

    public void Cancel(string reason, UserId cancelledBy)
    {
        if (Status is SalesOrderStatus.Delivered or SalesOrderStatus.Closed or SalesOrderStatus.Cancelled)
            throw new InvalidOperationException($"Cannot cancel an order in '{Status}' status.");

        Status = SalesOrderStatus.Cancelled;
        CancellationReason = reason;
        CancelledBy = cancelledBy;
        CancelledAt = DateTimeOffset.UtcNow;
        SetUpdated(cancelledBy);
        RaiseDomainEvent(new SalesOrderCancelledEvent(TenantId, Id, reason));
    }

    public void FinalizeLandedCost(
        decimal actualProductionCost,
        decimal freightCost,
        decimal insuranceCost,
        decimal customsDuty,
        decimal brokerageFee,
        decimal commissionAmount,
        decimal otherCharges,
        UserId finalizedBy)
    {
        ActualProductionCost = actualProductionCost;
        FreightCost = freightCost;
        InsuranceCost = insuranceCost;
        CustomsDuty = customsDuty;
        BrokerageFee = brokerageFee;
        CommissionAmount = commissionAmount;
        TotalLandedCost = actualProductionCost + freightCost + insuranceCost +
                          customsDuty + brokerageFee + commissionAmount + otherCharges;
        ActualGrossMarginPct = TotalValue == 0 ? 0
            : Math.Round((TotalValue - TotalLandedCost) / TotalValue * 100, 4);
        SetUpdated(finalizedBy);
    }

    public void Close(UserId closedBy)
    {
        EnsureStatus(SalesOrderStatus.Delivered);
        Status = SalesOrderStatus.Closed;
        SetUpdated(closedBy);
        RaiseDomainEvent(new SalesOrderClosedEvent(TenantId, Id, ActualGrossMarginPct ?? 0));
    }

    private void EnsureStatus(params SalesOrderStatus[] validStatuses)
    {
        if (!validStatuses.Contains(Status))
            throw new InvalidOperationException(
                $"Action not valid when order is in '{Status}' status.");
    }
}

public enum SalesOrderStatus
{
    Draft, Confirmed, InProduction, QCInProgress, QCPassed,
    ReadyForDispatch, Dispatched, PartiallyDelivered,
    Delivered, Closed, OnHold, Cancelled
}
