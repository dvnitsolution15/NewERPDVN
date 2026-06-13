using DVN.EOS.Commercial.Domain;
using DVN.EOS.CustomerRelations.Domain;
using DVN.EOS.SharedKernel.Primitives;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using DVN.EOS.Web.Infrastructure.Persistence;

namespace DVN.EOS.Web.Infrastructure.Services;

public class CommercialPdfService(EosDbContext db)
{
    private const string Navy  = "#1B2A4A";
    private const string Gold  = "#C8971B";
    private const string Light = "#F5F7FA";
    private const string Border= "#D1D9E6";

    // ── QUOTATION ────────────────────────────────────────────────────
    public async Task<byte[]> QuotationPdfAsync(Guid id, TenantId tenantId, CancellationToken ct)
    {
        var q = await db.Set<Quotation>()
            .Include(x => x.LineItems)
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId && !x.IsDeleted, ct)
            ?? throw new KeyNotFoundException($"Quotation {id} not found");

        var customer = await db.Set<Customer>()
            .FirstOrDefaultAsync(x => x.Id == q.CustomerId && !x.IsDeleted, ct);

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4); page.Margin(40);
            page.DefaultTextStyle(t => t.FontSize(9).FontFamily("Arial"));
            page.Header().Element(c => BuildHeader(c, "QUOTATION", q.QuotationNumber));
            page.Content().Column(col =>
            {
                col.Item().Element(c => BuildMetaRow(c,
                    ("Date",         q.QuotationDate.ToString("dd MMM yyyy")),
                    ("Valid Until",  q.ValidUntilDate.ToString("dd MMM yyyy")),
                    ("Status",       q.Status.ToString()),
                    ("Currency",     q.CurrencyCode)));
                col.Item().PaddingTop(10).Element(c => BuildCustomerBox(c, customer));
                col.Item().PaddingTop(14).Element(c => BuildLineItems(c,
                    q.LineItems.OrderBy(l => l.Sequence).ToList(),
                    l => (l.ProductDescription, (string?)null, l.Quantity, l.UnitPrice, l.TotalPrice, l.CurrencyCode)));
                col.Item().PaddingTop(10).Element(c => BuildTotalsBox(c, q.TotalValue, q.CurrencyCode));
                if (!string.IsNullOrEmpty(q.PaymentTerms) || !string.IsNullOrEmpty(q.DeliveryTerms))
                    col.Item().PaddingTop(12).Element(c => BuildTermsBox(c, q.PaymentTerms, q.DeliveryTerms, null));
                col.Item().PaddingTop(24).Element(BuildSignatures);
            });
            page.Footer().Element(BuildFooter);
        })).GeneratePdf();
    }

    // ── PROFORMA INVOICE ─────────────────────────────────────────────
    public async Task<byte[]> ProformaInvoicePdfAsync(Guid id, TenantId tenantId, CancellationToken ct)
    {
        var pi = await db.Set<ProformaInvoice>()
            .Include(x => x.LineItems)
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId && !x.IsDeleted, ct)
            ?? throw new KeyNotFoundException($"Proforma Invoice {id} not found");

        var customer = await db.Set<Customer>()
            .FirstOrDefaultAsync(x => x.Id == pi.CustomerId && !x.IsDeleted, ct);

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4); page.Margin(40);
            page.DefaultTextStyle(t => t.FontSize(9).FontFamily("Arial"));
            page.Header().Element(c => BuildHeader(c, "PROFORMA INVOICE", pi.PINumber));
            page.Content().Column(col =>
            {
                col.Item().Element(c => BuildMetaRow(c,
                    ("PI Date",      pi.PIDate.ToString("dd MMM yyyy")),
                    ("Expiry Date",  pi.ExpiryDate.ToString("dd MMM yyyy")),
                    ("Status",       pi.Status.ToString()),
                    ("Currency",     pi.CurrencyCode)));
                col.Item().PaddingTop(10).Element(c => BuildCustomerBox(c, customer));
                col.Item().PaddingTop(14).Element(c => BuildLineItems(c,
                    pi.LineItems.OrderBy(l => l.Sequence).ToList(),
                    l => (l.ProductDescription, (string?)null, l.Quantity, l.UnitPrice, l.TotalPrice, l.CurrencyCode)));
                col.Item().PaddingTop(10).Element(c => BuildTotalsBox(c, pi.TotalValue, pi.CurrencyCode));
                if (!string.IsNullOrEmpty(pi.PaymentTerms))
                    col.Item().PaddingTop(12).Element(c => BuildTermsBox(c, pi.PaymentTerms, null, pi.BankingDetails));
                col.Item().PaddingTop(24).Element(BuildSignatures);
            });
            page.Footer().Element(BuildFooter);
        })).GeneratePdf();
    }

    // ── SALES ORDER ──────────────────────────────────────────────────
    public async Task<byte[]> SalesOrderPdfAsync(Guid id, TenantId tenantId, CancellationToken ct)
    {
        var so = await db.Set<SalesOrder>()
            .Include(x => x.LineItems)
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId && !x.IsDeleted, ct)
            ?? throw new KeyNotFoundException($"Sales Order {id} not found");

        var customer = await db.Set<Customer>()
            .FirstOrDefaultAsync(x => x.Id == so.CustomerId && !x.IsDeleted, ct);

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4); page.Margin(40);
            page.DefaultTextStyle(t => t.FontSize(9).FontFamily("Arial"));
            page.Header().Element(c => BuildHeader(c, "SALES ORDER CONFIRMATION", so.OrderNumber));
            page.Content().Column(col =>
            {
                col.Item().Element(c => BuildMetaRow(c,
                    ("Order Date",    so.OrderDate.ToString("dd MMM yyyy")),
                    ("Delivery",      so.ConfirmedDeliveryDate?.ToString("dd MMM yyyy") ?? "TBD"),
                    ("Status",        so.Status.ToString()),
                    ("Currency",      so.CurrencyCode)));
                col.Item().PaddingTop(10).Element(c => BuildCustomerBox(c, customer));
                col.Item().PaddingTop(14).Element(c => BuildLineItems(c,
                    so.LineItems.OrderBy(l => l.Sequence).ToList(),
                    l => (l.ProductDescription, l.ProductionStatus, l.Quantity, l.UnitPrice, l.TotalPrice, l.CurrencyCode)));
                col.Item().PaddingTop(10).Element(c => BuildOrderTotals(c, so));
                if (!string.IsNullOrEmpty(so.PaymentTerms) || !string.IsNullOrEmpty(so.SpecialInstructions))
                    col.Item().PaddingTop(12).Element(c => BuildTermsBox(c, so.PaymentTerms, null, so.SpecialInstructions));
                col.Item().PaddingTop(24).Element(BuildSignatures);
            });
            page.Footer().Element(BuildFooter);
        })).GeneratePdf();
    }

    // ════════════════════════════════════════════════════════════════
    //  COMPONENTS
    // ════════════════════════════════════════════════════════════════

    private static void BuildHeader(IContainer c, string docType, string docNumber)
    {
        c.BorderBottom(2).BorderColor(Gold).PaddingBottom(10).Row(row =>
        {
            row.RelativeItem().Column(col =>
            {
                col.Item().Text("DVN JEWELRY").FontSize(18).Bold().FontColor(Navy);
                col.Item().Text("B2B Manufacturing Division").FontSize(8).FontColor("#6B7280");
                col.Item().PaddingTop(2).Text("GSTIN: 24XXXXX0000X1ZX  |  IEC: XXXXXXXXXX").FontSize(7).FontColor("#9CA3AF");
            });
            row.ConstantItem(160).Background(Navy).Padding(8).Column(col =>
            {
                col.Item().AlignCenter().Text(docType).FontSize(9).Bold().FontColor(Colors.White);
                col.Item().AlignCenter().Text(docNumber).FontSize(13).Bold().FontColor(Gold);
            });
        });
    }

    private static void BuildMetaRow(IContainer c, params (string Label, string Value)[] fields)
    {
        c.Background(Light).Border(1).BorderColor(Border).Padding(8).Row(row =>
        {
            foreach (var (label, value) in fields)
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text(label.ToUpper()).FontSize(7).FontColor("#6B7280");
                    col.Item().Text(value).FontSize(9).Bold().FontColor(Navy);
                });
        });
    }

    private static void BuildCustomerBox(IContainer c, Customer? customer)
    {
        c.Border(1).BorderColor(Border).Padding(10).Column(col =>
        {
            col.Item().Text("BILL TO").FontSize(7).Bold().FontColor(Gold);
            col.Item().PaddingTop(3).Text(customer?.LegalName ?? "—").FontSize(11).Bold().FontColor(Navy);
            if (!string.IsNullOrEmpty(customer?.TradeName))
                col.Item().Text(customer.TradeName).FontSize(9).FontColor("#374151");
            col.Item().Text($"{customer?.Country ?? ""}  |  {customer?.CurrencyCode ?? ""}").FontSize(8).FontColor("#6B7280");
            if (!string.IsNullOrEmpty(customer?.TaxId))
                col.Item().Text($"Tax ID: {customer.TaxId}").FontSize(8).FontColor("#6B7280");
        });
    }

    private static void BuildLineItems<T>(IContainer c, IList<T> items,
        Func<T, (string Desc, string? Status, int Qty, decimal Unit, decimal Total, string Curr)> map)
    {
        c.Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.ConstantColumn(24);
                cols.RelativeColumn(4);
                cols.ConstantColumn(55);
                cols.ConstantColumn(40);
                cols.ConstantColumn(72);
                cols.ConstantColumn(72);
            });

            table.Header(h =>
            {
                foreach (var hdr in new[] { "#", "DESCRIPTION", "STATUS", "QTY", "UNIT PRICE", "TOTAL" })
                    h.Cell().Background(Navy).Padding(5).AlignCenter()
                        .Text(hdr).FontSize(8).Bold().FontColor(Colors.White);
            });

            for (int i = 0; i < items.Count; i++)
            {
                var (desc, status, qty, unit, total, curr) = map(items[i]);
                string bg = i % 2 == 0 ? Colors.White : "#F5F7FA";

                table.Cell().Background(bg).BorderBottom(1).BorderColor(Border).Padding(5).AlignCenter()
                    .Text($"{i + 1}").FontSize(8).FontColor("#6B7280");
                table.Cell().Background(bg).BorderBottom(1).BorderColor(Border).Padding(5)
                    .Text(desc).FontSize(8.5f);
                table.Cell().Background(bg).BorderBottom(1).BorderColor(Border).Padding(5).AlignCenter()
                    .Text(status ?? "").FontSize(8).FontColor("#6B7280");
                table.Cell().Background(bg).BorderBottom(1).BorderColor(Border).Padding(5).AlignCenter()
                    .Text($"{qty}").FontSize(8);
                table.Cell().Background(bg).BorderBottom(1).BorderColor(Border).Padding(5).AlignRight()
                    .Text($"{curr} {unit:N2}").FontSize(8);
                table.Cell().Background(bg).BorderBottom(1).BorderColor(Border).Padding(5).AlignRight()
                    .Text($"{curr} {total:N2}").FontSize(8).Bold();
            }
        });
    }

    private static void BuildTotalsBox(IContainer c, decimal total, string currency)
    {
        c.AlignRight().Width(210).Border(1).BorderColor(Border)
            .Background(Navy).Padding(8).Row(row =>
            {
                row.RelativeItem().Text("TOTAL AMOUNT").FontSize(9).Bold().FontColor(Colors.White);
                row.AutoItem().Text($"{currency} {total:N2}").FontSize(11).Bold().FontColor(Gold);
            });
    }

    private static void BuildOrderTotals(IContainer c, SalesOrder so)
    {
        c.AlignRight().Width(230).Border(1).BorderColor(Border).Column(col =>
        {
            void Row(string label, decimal val, bool isTotal = false)
            {
                col.Item().Background(isTotal ? Navy : Colors.White)
                    .BorderBottom(1).BorderColor(Border).Padding(6).Row(r =>
                    {
                        r.RelativeItem().Text(label).FontSize(8)
                            .FontColor(isTotal ? Colors.White : "#374151");
                        r.AutoItem().Text($"{so.CurrencyCode} {val:N2}").FontSize(isTotal ? 10 : 8)
                            .Bold().FontColor(isTotal ? Gold : Colors.Black);
                    });
            }
            Row("Subtotal",    so.TotalValue);
            Row("Tax",         so.TaxAmount);
            Row("Discount",    so.DiscountAmount);
            Row("NET PAYABLE", so.NetPayable, isTotal: true);
        });
    }

    private static void BuildTermsBox(IContainer c, string? payment, string? delivery, string? notes)
    {
        c.Border(1).BorderColor(Border).Padding(10).Column(col =>
        {
            col.Item().Text("TERMS & CONDITIONS").FontSize(7).Bold().FontColor(Gold);
            col.Item().PaddingTop(4).Row(row =>
            {
                if (!string.IsNullOrEmpty(payment))
                    row.RelativeItem().Column(inner =>
                    {
                        inner.Item().Text("Payment Terms").FontSize(8).Bold().FontColor(Navy);
                        inner.Item().Text(payment).FontSize(8);
                    });
                if (!string.IsNullOrEmpty(delivery))
                    row.RelativeItem().Column(inner =>
                    {
                        inner.Item().Text("Delivery Terms").FontSize(8).Bold().FontColor(Navy);
                        inner.Item().Text(delivery).FontSize(8);
                    });
            });
            if (!string.IsNullOrEmpty(notes))
                col.Item().PaddingTop(6).Text(notes).FontSize(8).FontColor("#4B5563");
        });
    }

    private static void BuildSignatures(IContainer c)
    {
        c.Row(row =>
        {
            void Block(IContainer cell, string role)
                => cell.BorderTop(1).BorderColor(Border).PaddingTop(6).Column(col =>
                {
                    col.Item().Text(role).FontSize(7).FontColor("#6B7280");
                    col.Item().PaddingTop(22).Text("Authorised Signatory").FontSize(7).FontColor("#9CA3AF");
                    col.Item().Text("DVN Jewelry").FontSize(7).FontColor("#9CA3AF");
                });

            row.RelativeItem().Element(c => Block(c, "PREPARED BY"));
            row.ConstantItem(50);
            row.RelativeItem().Element(c => Block(c, "APPROVED BY"));
            row.ConstantItem(50);
            row.RelativeItem().Element(c => Block(c, "CUSTOMER ACCEPTANCE"));
        });
    }

    private static void BuildFooter(IContainer c)
    {
        c.BorderTop(1).BorderColor(Border).PaddingTop(4).Row(row =>
        {
            row.RelativeItem().Text("DVN Jewelry  |  Confidential — Not for redistribution")
               .FontSize(7).FontColor("#9CA3AF");
            row.AutoItem().Text(t =>
            {
                t.Span("Page ").FontSize(7).FontColor("#9CA3AF");
                t.CurrentPageNumber().FontSize(7).FontColor(Navy);
                t.Span(" of ").FontSize(7).FontColor("#9CA3AF");
                t.TotalPages().FontSize(7).FontColor(Navy);
            });
        });
    }
}
