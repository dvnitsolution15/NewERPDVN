using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SysIO = global::System.IO;

namespace DVN.EOS.Web.Infrastructure.Sales;

public class DvnQuotationPdfService(IWebHostEnvironment env)
{
    private const string Navy   = "#1B2A4A";
    private const string Gold   = "#C8971B";
    private const string Light  = "#F5F7FA";
    private const string Border = "#D1D9E6";

    public byte[] QuotationPdf(SalesQuotation q)
    {
        var webRoot = env.WebRootPath ?? SysIO.Path.Combine(env.ContentRootPath, "wwwroot");
        var lines = q.Lines.OrderBy(l => l.Sequence).ToList();

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(36);
            page.DefaultTextStyle(t => t.FontSize(9).FontFamily("Arial"));
            page.Header().Element(c => BuildHeader(c, q));
            page.Content().PaddingTop(10).Column(col =>
            {
                col.Item().Element(c => BuildMetaRow(c, q));
                col.Item().PaddingTop(10).Element(c => BuildCustomerBox(c, q));
                col.Item().PaddingTop(14).Text("MATERIAL-WISE / DESIGN-WISE / QUANTITY-WISE PRICE BREAKDOWN")
                    .FontSize(8.5f).Bold().FontColor(Navy);
                for (int i = 0; i < lines.Count; i++)
                    col.Item().PaddingTop(8).Element(c => BuildLineCard(c, lines[i], i + 1, webRoot));
                col.Item().PaddingTop(12).Element(c => BuildTotalsBox(c, q));
                if (!string.IsNullOrEmpty(q.PaymentTerms) || !string.IsNullOrEmpty(q.DeliveryTerms) || !string.IsNullOrEmpty(q.Remarks))
                    col.Item().PaddingTop(12).Element(c => BuildTermsBox(c, q));
                col.Item().PaddingTop(20).Element(BuildSignatures);
            });
            page.Footer().Element(BuildFooter);
        })).GeneratePdf();
    }

    // ── Components ──────────────────────────────────────────────────

    private static void BuildHeader(IContainer c, SalesQuotation q)
    {
        c.BorderBottom(2).BorderColor(Gold).PaddingBottom(10).Row(row =>
        {
            row.RelativeItem().Column(col =>
            {
                col.Item().Text("DVN JEWELRY FACTORY").FontSize(18).Bold().FontColor(Navy);
                col.Item().Text("Bulk Jewelry Manufacturing & Export Division").FontSize(8).FontColor("#6B7280");
            });
            row.ConstantItem(180).Background(Navy).Padding(8).Column(col =>
            {
                col.Item().AlignCenter().Text("DETAILED QUOTATION").FontSize(9).Bold().FontColor(Colors.White);
                col.Item().AlignCenter().Text(q.QuotationNo).FontSize(13).Bold().FontColor(Gold);
            });
        });
    }

    private static void BuildMetaRow(IContainer c, SalesQuotation q)
    {
        c.Background(Light).Border(1).BorderColor(Border).Padding(8).Row(row =>
        {
            void Field(string label, string value) => row.RelativeItem().Column(col =>
            {
                col.Item().Text(label.ToUpper()).FontSize(7).FontColor("#6B7280");
                col.Item().Text(value).FontSize(9).Bold().FontColor(Navy);
            });
            Field("Date", q.QuotationDate.ToString("dd MMM yyyy"));
            Field("Valid Until", q.ValidUntilDate.ToString("dd MMM yyyy"));
            Field("Currency", q.Currency);
            Field("Status", q.Status);
        });
    }

    private static void BuildCustomerBox(IContainer c, SalesQuotation q)
    {
        c.Border(1).BorderColor(Border).Padding(10).Column(col =>
        {
            col.Item().Text("QUOTED TO").FontSize(7).Bold().FontColor(Gold);
            col.Item().PaddingTop(3).Text(q.CustomerName).FontSize(11).Bold().FontColor(Navy);
            if (!string.IsNullOrEmpty(q.CustomerEmail))
                col.Item().Text(q.CustomerEmail).FontSize(8).FontColor("#6B7280");
        });
    }

    private static void BuildLineCard(IContainer c, SalesQuotationLine l, int seq, string webRoot)
    {
        c.Border(1).BorderColor(Border).Padding(8).Row(row =>
        {
            row.ConstantItem(64).Height(64).Border(1).BorderColor(Border).Background(Light)
               .AlignMiddle().AlignCenter().Element(ic => RenderImage(ic, l.ImageUrl, webRoot));
            row.ConstantItem(10);
            row.RelativeItem().Column(col =>
            {
                col.Item().Row(r =>
                {
                    r.RelativeItem().Text(t =>
                    {
                        t.Span($"{seq}. ").FontSize(9).Bold().FontColor("#6B7280");
                        t.Span(l.Description).FontSize(10).Bold().FontColor(Navy);
                    });
                    if (!string.IsNullOrEmpty(l.DesignSKU))
                        r.AutoItem().Background(Navy).Padding(3).Text(l.DesignSKU).FontSize(7).FontColor(Colors.White);
                });
                col.Item().PaddingTop(2).Text(t =>
                {
                    if (!string.IsNullOrEmpty(l.MetalSpec))
                    {
                        t.Span("Material: ").FontSize(8).FontColor("#6B7280");
                        t.Span(l.MetalSpec).FontSize(8).FontColor("#374151");
                        t.Span("    ");
                    }
                    if (!string.IsNullOrEmpty(l.Size))
                    {
                        t.Span("Size: ").FontSize(8).FontColor("#6B7280");
                        t.Span(l.Size).FontSize(8).FontColor("#374151");
                        t.Span("    ");
                    }
                    t.Span("Wt/pc: ").FontSize(8).FontColor("#6B7280");
                    t.Span($"{l.NetWeightGrams:N3} g").FontSize(8).FontColor("#374151");
                });
                col.Item().PaddingTop(6).Row(r =>
                {
                    void Stat(string label, string value, bool emphasize = false) => r.RelativeItem().Column(ic =>
                    {
                        ic.Item().Text(label.ToUpper()).FontSize(6.5f).FontColor("#9CA3AF");
                        ic.Item().Text(value).FontSize(emphasize ? 9.5f : 8.5f).Bold().FontColor(emphasize ? Gold : Navy);
                    });
                    Stat("Qty", $"{l.Quantity} {l.Unit}  ({l.TotalPcs} pcs)");
                    Stat("Unit ₹", $"₹ {l.UnitPriceINR:N2}");
                    Stat("Unit $", $"$ {l.UnitPriceUSD:N2}");
                    Stat("Total ₹", $"₹ {l.TotalPriceINR:N2}", emphasize: true);
                    Stat("Total $", $"$ {l.TotalPriceUSD:N2}", emphasize: true);
                });
            });
        });
    }

    private static void RenderImage(IContainer c, string? imageUrl, string webRoot)
    {
        if (!string.IsNullOrEmpty(imageUrl))
        {
            try
            {
                var rel = imageUrl.TrimStart('/').Replace('/', SysIO.Path.DirectorySeparatorChar);
                var path = SysIO.Path.Combine(webRoot, rel);
                if (SysIO.File.Exists(path))
                {
                    c.Image(SysIO.File.ReadAllBytes(path)).FitArea();
                    return;
                }
            }
            catch { /* fall through to placeholder on any read/decode failure */ }
        }
        c.AlignCenter().Text("No\nImage").FontSize(6).FontColor("#9CA3AF");
    }

    private static void BuildTotalsBox(IContainer c, SalesQuotation q)
    {
        c.AlignRight().Width(260).Border(1).BorderColor(Border).Column(col =>
        {
            void Row(string label, string inrVal, string usdVal, bool isTotal = false) =>
                col.Item().Background(isTotal ? Navy : Colors.White)
                    .BorderBottom(1).BorderColor(Border).Padding(6).Row(r =>
                    {
                        r.RelativeItem().Text(label).FontSize(8).FontColor(isTotal ? Colors.White : "#374151");
                        r.ConstantItem(110).AlignRight().Text(inrVal).FontSize(isTotal ? 9 : 8).Bold().FontColor(isTotal ? Gold : Colors.Black);
                        r.ConstantItem(90).AlignRight().Text(usdVal).FontSize(isTotal ? 9 : 8).Bold().FontColor(isTotal ? Gold : Colors.Black);
                    });
            Row("Subtotal", $"₹ {q.SubTotalINR:N2}", $"$ {q.SubTotalUSD:N2}");
            if (q.DiscountPct > 0)
                Row($"Discount ({q.DiscountPct:N1}%)", "", "");
            Row("GRAND TOTAL", $"₹ {q.TotalValueINR:N2}", $"$ {q.TotalValueUSD:N2}", isTotal: true);
        });
    }

    private static void BuildTermsBox(IContainer c, SalesQuotation q)
    {
        c.Border(1).BorderColor(Border).Padding(10).Column(col =>
        {
            col.Item().Text("TERMS & REMARKS").FontSize(7).Bold().FontColor(Gold);
            col.Item().PaddingTop(4).Row(row =>
            {
                if (!string.IsNullOrEmpty(q.PaymentTerms))
                    row.RelativeItem().Column(inner =>
                    {
                        inner.Item().Text("Payment Terms").FontSize(8).Bold().FontColor(Navy);
                        inner.Item().Text(q.PaymentTerms).FontSize(8);
                    });
                if (!string.IsNullOrEmpty(q.DeliveryTerms))
                    row.RelativeItem().Column(inner =>
                    {
                        inner.Item().Text("Delivery Terms").FontSize(8).Bold().FontColor(Navy);
                        inner.Item().Text(q.DeliveryTerms).FontSize(8);
                    });
            });
            if (!string.IsNullOrEmpty(q.Remarks))
                col.Item().PaddingTop(6).Text(q.Remarks).FontSize(8).FontColor("#4B5563");
        });
    }

    private static void BuildSignatures(IContainer c)
    {
        c.Row(row =>
        {
            void Block(IContainer cell, string role) => cell.BorderTop(1).BorderColor(Border).PaddingTop(6).Column(col =>
            {
                col.Item().Text(role).FontSize(7).FontColor("#6B7280");
                col.Item().PaddingTop(22).Text("Authorised Signatory").FontSize(7).FontColor("#9CA3AF");
                col.Item().Text("DVN Jewelry Factory").FontSize(7).FontColor("#9CA3AF");
            });
            row.RelativeItem().Element(c => Block(c, "PREPARED BY"));
            row.ConstantItem(50);
            row.RelativeItem().Element(c => Block(c, "CUSTOMER ACCEPTANCE"));
        });
    }

    private static void BuildFooter(IContainer c)
    {
        c.BorderTop(1).BorderColor(Border).PaddingTop(4).Row(row =>
        {
            row.RelativeItem().Text("DVN Jewelry Factory  |  Confidential — Not for redistribution")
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
