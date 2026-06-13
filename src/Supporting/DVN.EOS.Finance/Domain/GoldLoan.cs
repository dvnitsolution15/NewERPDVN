using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Finance.Domain;

public class GoldLoan : AggregateRoot<Guid>
{
    public string LoanReference { get; private set; } = default!;
    public string LenderName { get; private set; } = default!;
    public string MetalType { get; private set; } = "Gold";
    public decimal Karat { get; private set; }
    public decimal WeightBorrowedGrams { get; private set; }
    public DateOnly LoanDate { get; private set; }
    public decimal InterestRatePct { get; private set; }
    public string Status { get; private set; } = "Active";
    public decimal WeightRepaidGrams { get; private set; }
    public decimal InterestPaid { get; private set; }
    public decimal OutstandingWeightGrams => WeightBorrowedGrams - WeightRepaidGrams;

    private GoldLoan() { }

    public static GoldLoan Create(TenantId tenantId, string reference, string lenderName,
        string metalType, decimal karat, decimal weightGrams, DateOnly loanDate,
        decimal interestRatePct, UserId createdBy)
    {
        var loan = new GoldLoan
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            LoanReference = reference,
            LenderName = lenderName,
            MetalType = metalType,
            Karat = karat,
            WeightBorrowedGrams = weightGrams,
            LoanDate = loanDate,
            InterestRatePct = interestRatePct,
            Status = "Active"
        };
        loan.SetCreated(createdBy);
        return loan;
    }

    public void RecordRepayment(decimal weightGrams, decimal interest, UserId recordedBy)
    {
        WeightRepaidGrams += weightGrams;
        InterestPaid += interest;
        Status = OutstandingWeightGrams <= 0 ? "Closed" : "PartiallyRepaid";
        SetUpdated(recordedBy);
    }
}
