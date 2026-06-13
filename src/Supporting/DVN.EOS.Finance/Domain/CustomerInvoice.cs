using DVN.EOS.SharedKernel.Domain;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Finance.Domain;

public enum InvoiceStatus { Draft, Posted, PartiallyPaid, Paid, Overdue, Disputed, Reversed }

public class CustomerInvoice : AggregateRoot<Guid>
{
    public string InvoiceNumber { get; private set; } = default!;
    public Guid CustomerId { get; private set; }
    public Guid? OrderId { get; private set; }
    public DateOnly InvoiceDate { get; private set; }
    public DateOnly DueDate { get; private set; }
    public decimal SubtotalAmount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public decimal OutstandingAmount => TotalAmount - PaidAmount;
    public string CurrencyCode { get; private set; } = "USD";
    public string? PaymentTerms { get; private set; }
    public InvoiceStatus Status { get; private set; }
    public Guid? JournalId { get; private set; }
    public Guid? DocumentId { get; private set; }

    private CustomerInvoice() { }

    public static CustomerInvoice Create(TenantId tenantId, string invoiceNumber, Guid customerId,
        Guid? orderId, DateOnly dueDate, decimal subtotal, decimal tax, string currency,
        string? paymentTerms, UserId createdBy)
    {
        var inv = new CustomerInvoice
        {
            Id = Guid.NewGuid(), TenantId = tenantId, InvoiceNumber = invoiceNumber,
            CustomerId = customerId, OrderId = orderId,
            InvoiceDate = DateOnly.FromDateTime(DateTime.UtcNow),
            DueDate = dueDate, SubtotalAmount = subtotal, TaxAmount = tax,
            TotalAmount = subtotal + tax, CurrencyCode = currency,
            PaymentTerms = paymentTerms, Status = InvoiceStatus.Draft
        };
        inv.SetCreated(createdBy);
        return inv;
    }

    public void Post(Guid journalId, UserId approvedBy)
    {
        if (Status != InvoiceStatus.Draft) throw new InvalidOperationException("Only draft invoices can be posted.");
        JournalId = journalId; Status = InvoiceStatus.Posted; SetUpdated(approvedBy);
    }

    public void RecordPayment(decimal amount, UserId recordedBy)
    {
        if (amount <= 0) throw new ArgumentException("Payment amount must be positive.");
        PaidAmount = Math.Min(TotalAmount, PaidAmount + amount);
        Status = PaidAmount >= TotalAmount ? InvoiceStatus.Paid : InvoiceStatus.PartiallyPaid;
        SetUpdated(recordedBy);
    }

    public void MarkOverdue() { if (Status == InvoiceStatus.Posted || Status == InvoiceStatus.PartiallyPaid) Status = InvoiceStatus.Overdue; }
}
