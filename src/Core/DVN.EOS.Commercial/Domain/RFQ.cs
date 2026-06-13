using DVN.EOS.Commercial.Domain.Events;
using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Commercial.Domain;

public class RFQ : AggregateRoot<Guid>
{
    private readonly List<NegotiationRound> _negotiationRounds = new();

    public string RFQNumber { get; private set; } = default!;
    public Guid? CustomerId { get; private set; }
    public string? ProspectName { get; private set; }
    public string Source { get; private set; } = "Manual";
    public string Title { get; private set; } = default!;
    public string? Description { get; private set; }
    public string? ProductCategory { get; private set; }
    public int? QuantityRequired { get; private set; }
    public decimal? TargetPrice { get; private set; }
    public string? TargetCurrency { get; private set; }
    public DateOnly? RequiredByDate { get; private set; }
    public UserId? AssignedTo { get; private set; }
    public DateTimeOffset? AssignedAt { get; private set; }
    public Guid? CostingId { get; private set; }
    public Guid? QuotationId { get; private set; }
    public Guid? PIId { get; private set; }
    public Guid? SalesOrderId { get; private set; }
    public RFQStatus Status { get; private set; }
    public string? LostReason { get; private set; }
    public string? NoBidReason { get; private set; }
    public DateTimeOffset? WonAt { get; private set; }
    public DateTimeOffset? LostAt { get; private set; }

    public IReadOnlyList<NegotiationRound> NegotiationRounds => _negotiationRounds.AsReadOnly();

    private RFQ() { }

    public static RFQ Create(
        TenantId tenantId,
        string rfqNumber,
        string title,
        string? description,
        Guid? customerId,
        string? prospectName,
        string source,
        string? productCategory,
        int? quantity,
        decimal? targetPrice,
        string? targetCurrency,
        DateOnly? requiredByDate,
        UserId createdBy)
    {
        var rfq = new RFQ
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            RFQNumber = rfqNumber,
            Title = title,
            Description = description,
            CustomerId = customerId,
            ProspectName = prospectName,
            Source = source,
            ProductCategory = productCategory,
            QuantityRequired = quantity,
            TargetPrice = targetPrice,
            TargetCurrency = targetCurrency,
            RequiredByDate = requiredByDate,
            Status = RFQStatus.New
        };
        rfq.SetCreated(createdBy);
        rfq.RaiseDomainEvent(new RFQReceivedEvent(tenantId, rfq.Id, customerId, source));
        return rfq;
    }

    public void Assign(UserId assignedTo, UserId assignedBy)
    {
        EnsureNotTerminal();
        AssignedTo = assignedTo;
        AssignedAt = DateTimeOffset.UtcNow;
        Status = RFQStatus.Assigned;
        SetUpdated(assignedBy);
        RaiseDomainEvent(new RFQAssignedEvent(TenantId, Id, assignedTo));
    }

    public void StartCosting(Guid costingId, UserId startedBy)
    {
        EnsureStatus(RFQStatus.Assigned, RFQStatus.UnderReview, RFQStatus.New);
        CostingId = costingId;
        Status = RFQStatus.CostingInProgress;
        SetUpdated(startedBy);
    }

    public void AttachQuotation(Guid quotationId, UserId updatedBy)
    {
        QuotationId = quotationId;
        Status = RFQStatus.Quoted;
        SetUpdated(updatedBy);
        RaiseDomainEvent(new QuotationGeneratedEvent(TenantId, Id, quotationId));
    }

    public void RecordNegotiation(
        decimal dvnOfferedPrice,
        decimal? customerCounterPrice,
        string currencyCode,
        string? notes,
        Guid? revisedCostingId,
        UserId negotiatedBy)
    {
        EnsureStatus(RFQStatus.Quoted, RFQStatus.Negotiation);
        var roundNumber = _negotiationRounds.Count + 1;
        _negotiationRounds.Add(NegotiationRound.Create(
            Id, roundNumber, dvnOfferedPrice, customerCounterPrice,
            currencyCode, notes, revisedCostingId, negotiatedBy));
        Status = RFQStatus.Negotiation;
        SetUpdated(negotiatedBy);
    }

    public void AttachPI(Guid piId, UserId updatedBy)
    {
        EnsureStatus(RFQStatus.Quoted, RFQStatus.Negotiation);
        PIId = piId;
        SetUpdated(updatedBy);
        RaiseDomainEvent(new ProformaInvoiceGeneratedEvent(TenantId, piId, Id, CustomerId ?? Guid.Empty));
    }

    public void MarkWon(Guid salesOrderId, UserId updatedBy)
    {
        EnsureStatus(RFQStatus.Quoted, RFQStatus.Negotiation);
        SalesOrderId = salesOrderId;
        Status = RFQStatus.Won;
        WonAt = DateTimeOffset.UtcNow;
        SetUpdated(updatedBy);
        RaiseDomainEvent(new RFQWonEvent(TenantId, Id, salesOrderId));
    }

    public void MarkLost(string reason, UserId updatedBy)
    {
        EnsureNotTerminal();
        Status = RFQStatus.Lost;
        LostReason = reason;
        LostAt = DateTimeOffset.UtcNow;
        SetUpdated(updatedBy);
        RaiseDomainEvent(new RFQLostEvent(TenantId, Id, reason));
    }

    public void MarkNoBid(string reason, UserId updatedBy)
    {
        EnsureStatus(RFQStatus.New, RFQStatus.UnderReview, RFQStatus.Assigned);
        Status = RFQStatus.NoBid;
        NoBidReason = reason;
        SetUpdated(updatedBy);
    }

    private void EnsureStatus(params RFQStatus[] validStatuses)
    {
        if (!validStatuses.Contains(Status))
            throw new InvalidOperationException(
                $"Action not valid when RFQ is in '{Status}' status.");
    }

    private void EnsureNotTerminal()
    {
        if (Status is RFQStatus.Won or RFQStatus.Lost or RFQStatus.NoBid or RFQStatus.Cancelled)
            throw new InvalidOperationException($"RFQ is in terminal status '{Status}'.");
    }
}

public enum RFQStatus
{
    New, UnderReview, Assigned, CostingInProgress, CostingApproval,
    Quoted, Negotiation, Won, Lost, NoBid, Expired, Cancelled
}
