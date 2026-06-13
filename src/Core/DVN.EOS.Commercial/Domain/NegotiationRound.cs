using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Commercial.Domain;

public class NegotiationRound : Entity<Guid>
{
    public Guid RFQId { get; private set; }
    public int RoundNumber { get; private set; }
    public decimal? DVNOfferedPrice { get; private set; }
    public decimal? CustomerCounterPrice { get; private set; }
    public string CurrencyCode { get; private set; } = default!;
    public string? Notes { get; private set; }
    public UserId NegotiatedBy { get; private set; } = default!;
    public DateTimeOffset NegotiatedAt { get; private set; }
    public Guid? RevisedCostingId { get; private set; }

    private NegotiationRound() { }

    public static NegotiationRound Create(
        Guid rfqId,
        int roundNumber,
        decimal? dvnOfferedPrice,
        decimal? customerCounterPrice,
        string currencyCode,
        string? notes,
        Guid? revisedCostingId,
        UserId negotiatedBy) =>
        new()
        {
            Id = Guid.NewGuid(),
            RFQId = rfqId,
            RoundNumber = roundNumber,
            DVNOfferedPrice = dvnOfferedPrice,
            CustomerCounterPrice = customerCounterPrice,
            CurrencyCode = currencyCode,
            Notes = notes,
            RevisedCostingId = revisedCostingId,
            NegotiatedBy = negotiatedBy,
            NegotiatedAt = DateTimeOffset.UtcNow
        };
}
