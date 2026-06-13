using ClosedXML.Excel;
using DVN.EOS.Web.Infrastructure.Masters;
using System.Text.Json;

namespace DVN.EOS.Web.Infrastructure.Sales;

public static class SalesExcelExporter
{
    static readonly string NavyHex      = "#1E3A5F";
    static readonly string NavyLightHex = "#2E5B9C";
    static readonly string HeaderGray   = "#F0F2F5";

    static readonly string[] MatGroupColors = {
        "#5B3A8B","#1E6B3F","#7B4F00","#1E3A7B","#7B1E1E",
        "#2E5B9C","#6B5B00","#0D4A3A","#7B3A00","#1E4A6B" };
    static readonly string[] MatCellColors = {
        "#FFF5EE","#F5EEF8","#EEFAF3","#EEF4FF","#FFEEEE",
        "#EEF8FF","#FFFFF0","#EEFFEE","#FFF8EE","#EEEEFF" };

    // ── Public entry points ───────────────────────────────────────────

    public static byte[] QuotationExcel(
        SalesQuotation q,
        string? webRootPath = null,
        PriceCalcConfig? cfg = null,
        IReadOnlyList<PriceCalcMaterial>? mats = null,
        IReadOnlyList<PriceCalcLaborRate>? labors = null)
    {
        using var wb = new XLWorkbook();
        var matList   = mats   ?? Array.Empty<PriceCalcMaterial>();
        var laborList = labors ?? Array.Empty<PriceCalcLaborRate>();
        AddPQSheet(wb, q, webRootPath, cfg, matList, laborList);
        return ToBytes(wb);
    }

    public static byte[] ProformaInvoiceExcel(SalesProformaInvoice pi, IEnumerable<SalesQuotation>? quotations = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Proforma Invoice");

        int totalCols = 9;
        SetColumnWidths(ws, new[] { 4, 12, 36, 20, 8, 8, 6, 10, 12 });

        int r = 1;
        MergeWrite(ws, r, 1, r, totalCols, "DVN GROUP");
        StyleHeader(ws, r, 1, r, totalCols, 18, bold: true);
        r++;
        MergeWrite(ws, r, 1, r, totalCols, "Fine Jewellery Manufacturer  ·  BIS Hallmarked  ·  Mumbai, India");
        StyleHeader(ws, r, 1, r, totalCols, 10, bold: false, light: true);
        r++; r++;
        MergeWrite(ws, r, 1, r, 3, "PROFORMA INVOICE");
        ws.Cell(r, 1).Style.Font.Bold = true; ws.Cell(r, 1).Style.Font.FontSize = 14;
        ws.Cell(r, 4).Value = pi.PINo; ws.Cell(r, 4).Style.Font.Bold = true; ws.Cell(r, 4).Style.Font.FontSize = 12;
        LabelValue(ws, r, 6, "PI Date:", pi.PIDate.ToString("dd MMM yyyy"));
        LabelValue(ws, r, 8, "Expiry:", pi.ExpiryDate.ToString("dd MMM yyyy"));
        r++;
        LabelValue(ws, r, 1, "Bill To:", pi.CustomerName, boldValue: true);
        LabelValue(ws, r, 6, "Delivery:", pi.ExpectedDeliveryDate?.ToString("dd MMM yyyy") ?? "—");
        if (!string.IsNullOrEmpty(pi.CustomerAddress)) { r++; LabelValue(ws, r, 2, "", pi.CustomerAddress); }
        if (!string.IsNullOrEmpty(pi.CustomerCity)) { r++; LabelValue(ws, r, 2, "", $"{pi.CustomerCity}, {pi.CustomerCountry}"); }
        r++;
        LabelValue(ws, r, 1, "Shipping Terms:", pi.ShippingTerms ?? "");
        LabelValue(ws, r, 6, "Currency:", pi.Currency);
        r++;
        LabelValue(ws, r, 1, "Port of Loading:", pi.PortOfLoading ?? "");
        LabelValue(ws, r, 6, "Exch. Rate:", $"₹{pi.ExchangeRateINR:0.00}/$1");
        r++;
        LabelValue(ws, r, 1, "Port of Discharge:", pi.PortOfDischarge ?? "");
        var qtList = quotations?.ToList();
        if (qtList is { Count: > 0 })
            LabelValue(ws, r, 6, "Ref. Quotation" + (qtList.Count > 1 ? "s" : "") + ":",
                string.Join(", ", qtList.Select(x => x.QuotationNo)));
        r++; r++;

        int headerRow = r;
        var headers = new[] { "#", "SKU", "Description", "Metal Spec", "Size", "Qty / Unit", "Pcs", "$/pc", "Total $" };
        for (int c = 0; c < headers.Length; c++)
        {
            ws.Cell(r, c + 1).Value = headers[c];
            ws.Cell(r, c + 1).Style.Font.Bold = true;
            ws.Cell(r, c + 1).Style.Fill.BackgroundColor = XLColor.FromHtml(NavyHex);
            ws.Cell(r, c + 1).Style.Font.FontColor = XLColor.White;
            ws.Cell(r, c + 1).Style.Alignment.Horizontal = c >= 7 ? XLAlignmentHorizontalValues.Right : XLAlignmentHorizontalValues.Left;
        }

        int firstDataRow = r + 1;
        foreach (var l in pi.Lines.OrderBy(x => x.Sequence))
        {
            r++;
            ws.Cell(r, 1).Value = l.Sequence;
            ws.Cell(r, 2).Value = l.DesignSKU;
            ws.Cell(r, 3).Value = l.Description;
            ws.Cell(r, 4).Value = l.MetalSpec + (!string.IsNullOrEmpty(l.StoneSpec) ? " / " + l.StoneSpec : "");
            ws.Cell(r, 5).Value = l.Size;
            ws.Cell(r, 6).Value = $"{l.Quantity} {l.Unit}";
            ws.Cell(r, 7).Value = l.TotalPcs;
            ws.Cell(r, 8).Value = l.UnitPriceUSD;  ws.Cell(r, 8).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(r, 9).Value = l.TotalPriceUSD; ws.Cell(r, 9).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(r, 9).Style.Font.Bold = true;
            if (r % 2 == 0) ws.Range(r, 1, r, totalCols).Style.Fill.BackgroundColor = XLColor.FromHtml(HeaderGray);
        }

        if (r >= firstDataRow) ws.Range(headerRow, 1, r, totalCols).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        ws.Range(headerRow, 1, r, totalCols).Style.Border.InsideBorder = XLBorderStyleValues.Hair;
        r += 2;
        TotalRow(ws, r, totalCols, "Sub Total:", $"${pi.SubTotalUSD:N2}"); r++;
        TotalRow(ws, r, totalCols, "Shipping Charges:", $"${pi.ShippingChargesUSD:N2}"); r++;
        if (pi.OtherChargesUSD > 0) { TotalRow(ws, r, totalCols, "Other Charges:", $"${pi.OtherChargesUSD:N2}"); r++; }
        TotalRow(ws, r, totalCols, "TOTAL PAYABLE (USD):", $"${pi.TotalPayableUSD:N2}", bold: true);
        ws.Cell(r, totalCols).Style.Fill.BackgroundColor = XLColor.FromHtml(NavyHex);
        ws.Cell(r, totalCols).Style.Font.FontColor = XLColor.White;
        r++;
        TotalRow(ws, r, totalCols, $"Advance Required ({pi.AdvanceRequiredPct}%):", $"${pi.AdvanceAmountUSD ?? 0:N2}"); r++;
        TotalRow(ws, r, totalCols, "Balance Due:", $"${pi.BalanceDueUSD ?? 0:N2}");
        r += 2;
        TermRow(ws, r, totalCols, "Payment Terms", pi.PaymentTerms);
        if (!string.IsNullOrEmpty(pi.Notes)) { r++; TermRow(ws, r, totalCols, "Notes", pi.Notes); }
        if (!string.IsNullOrEmpty(pi.BankingDetails))
        {
            r++;
            ws.Cell(r, 1).Value = "Banking Details:"; ws.Cell(r, 1).Style.Font.Bold = true;
            MergeWrite(ws, r, 2, r, totalCols, pi.BankingDetails);
        }
        r += 2;
        MergeWrite(ws, r, 1, r, totalCols,
            "This is a computer-generated Proforma Invoice. Please transfer advance to activate production. DVN Group · Mumbai, India.");
        ws.Cell(r, 1).Style.Font.Italic = true; ws.Cell(r, 1).Style.Font.FontSize = 8; ws.Cell(r, 1).Style.Font.FontColor = XLColor.Gray;
        ws.SheetView.FreezeRows(headerRow);
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.FitToPages(1, 0);
        return ToBytes(wb);
    }

    // ── Sheet 1: PQ Format — matches DVN "PQ FORMAT GOLD FILLED" template ─
    // Fixed left: Sr | SKU | Image | Description | Metal Spec | Size | Wt/pc | Stone Details | Stone$/pc | Chain$/pc | Findings | Findings$/pc
    // Dynamic: for each material — 7 qty price cols (metal+labour) + 1 spacer
    // Fixed right: CAD | CAM | Silicon | Silver Master | Rubber | Final Die | Dev Total $

    private static void AddPQSheet(XLWorkbook wb, SalesQuotation q, string? webRootPath,
        PriceCalcConfig? cfg,
        IReadOnlyList<PriceCalcMaterial> mats,
        IReadOnlyList<PriceCalcLaborRate> labors)
    {
        const int FIX     = 12;
        const int DEV_COLS = 7;
        int   matCount  = mats.Count;
        int   totalCols = FIX + matCount * 8 + DEV_COLS;
        int   devStart  = FIX + matCount * 8 + 1;
        int[] qtys      = { 3, 6, 15, 30, 60, 120, 240 };

        var ws = wb.Worksheets.Add("Price Quote");

        // ── Column widths ──────────────────────────────────────────────────
        ws.Column(1).Width = 5;   // Sr
        ws.Column(2).Width = 12;  // SKU
        ws.Column(3).Width = 13;  // Image
        ws.Column(4).Width = 28;  // Description
        ws.Column(5).Width = 22;  // Metal Spec
        ws.Column(6).Width = 8;   // Size
        ws.Column(7).Width = 9;   // Wt/pc
        ws.Column(8).Width = 24;  // Stone Details
        ws.Column(9).Width = 9;   // Stone $/pc
        ws.Column(10).Width = 9;  // Chain $/pc
        ws.Column(11).Width = 16; // Findings label
        ws.Column(12).Width = 9;  // Findings $/pc
        for (int m = 0; m < matCount; m++)
        {
            int sc = FIX + 1 + m * 8;
            for (int j = 0; j < 7; j++) ws.Column(sc + j).Width = 10;
            ws.Column(sc + 7).Width = 2;  // spacer between material groups
        }
        for (int d = 0; d < DEV_COLS - 1; d++) ws.Column(devStart + d).Width = 9;
        ws.Column(devStart + DEV_COLS - 1).Width = 11;

        int r = 1;

        // ── Company header ─────────────────────────────────────────────────
        MergeWrite(ws, r, 1, r, totalCols, "DVN GROUP");
        StyleHeader(ws, r, 1, r, totalCols, 18, bold: true);
        r++;
        MergeWrite(ws, r, 1, r, totalCols, "Fine Jewellery Manufacturer  ·  BIS Hallmarked  ·  Mumbai, India");
        StyleHeader(ws, r, 1, r, totalCols, 10, bold: false, light: true);
        r++; r++;

        // ── Quotation meta ─────────────────────────────────────────────────
        MergeWrite(ws, r, 1, r, 3, "QUOTATION");
        ws.Cell(r, 1).Style.Font.Bold = true; ws.Cell(r, 1).Style.Font.FontSize = 14;
        ws.Cell(r, 5).Value = q.QuotationNo; ws.Cell(r, 5).Style.Font.Bold = true; ws.Cell(r, 5).Style.Font.FontSize = 12;
        LabelValue(ws, r, 7, "Date:", q.QuotationDate.ToString("dd MMM yyyy"));
        LabelValue(ws, r, 10, "Valid Until:", q.ValidUntilDate.ToString("dd MMM yyyy"));
        LabelValue(ws, r, 13, "Status:", q.Status);
        r++;
        LabelValue(ws, r, 1, "Customer:", q.CustomerName, boldValue: true);
        LabelValue(ws, r, 7, "Email:", q.CustomerEmail ?? "");
        r++;
        LabelValue(ws, r, 1, "Grade:", q.GradeId == 1 ? "Grade A" : q.GradeId == 2 ? "Grade B" : "Grade C");
        LabelValue(ws, r, 7, "Currency:", q.Currency);
        r++;
        LabelValue(ws, r, 1, "Exch. Rate:", $"₹{q.ExchangeRateINR:0.00} / $1");
        r++; r++;

        // ── Row A: Material group labels (like row 9 in PQ FORMAT) ────────
        int materialLabelRow = r;
        ws.Row(r).Height = 18;
        ws.Range(r, 1, r, FIX).Style.Fill.BackgroundColor = XLColor.FromHtml(NavyHex);
        MergeWrite(ws, r, 1, r, FIX, "PRODUCT  ·  STONE  ·  CHAIN  ·  FINDINGS");
        ws.Range(r, 1, r, FIX).Style.Font.FontColor = XLColor.White;
        ws.Range(r, 1, r, FIX).Style.Font.Bold = true;
        ws.Range(r, 1, r, FIX).Style.Font.FontSize = 8;
        ws.Range(r, 1, r, FIX).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range(r, 1, r, FIX).Style.Alignment.Vertical   = XLAlignmentVerticalValues.Center;

        for (int m = 0; m < matCount; m++)
        {
            int    sc  = FIX + 1 + m * 8;
            var    mat = mats[m];
            string lbl = mat.MaterialName.Length > 0
                ? mat.MaterialName
                : mat.MaterialType.Replace("_", " ") + " " + mat.KaratLabel;
            ws.Range(r, sc, r, sc + 6).Merge().FirstCell().Value = lbl;
            string bg = MatGroupColors[m % MatGroupColors.Length];
            ws.Range(r, sc, r, sc + 6).Style.Fill.BackgroundColor      = XLColor.FromHtml(bg);
            ws.Range(r, sc, r, sc + 6).Style.Font.FontColor            = XLColor.White;
            ws.Range(r, sc, r, sc + 6).Style.Font.Bold                 = true;
            ws.Range(r, sc, r, sc + 6).Style.Font.FontSize             = 9;
            ws.Range(r, sc, r, sc + 6).Style.Alignment.Horizontal      = XLAlignmentHorizontalValues.Center;
            ws.Range(r, sc, r, sc + 6).Style.Alignment.Vertical        = XLAlignmentVerticalValues.Center;
        }
        ws.Range(r, devStart, r, devStart + DEV_COLS - 1).Merge().FirstCell().Value = "MASTER DEVELOPMENT";
        ws.Range(r, devStart, r, devStart + DEV_COLS - 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#7B4F1E");
        ws.Range(r, devStart, r, devStart + DEV_COLS - 1).Style.Font.FontColor       = XLColor.White;
        ws.Range(r, devStart, r, devStart + DEV_COLS - 1).Style.Font.Bold            = true;
        ws.Range(r, devStart, r, devStart + DEV_COLS - 1).Style.Font.FontSize        = 9;
        ws.Range(r, devStart, r, devStart + DEV_COLS - 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        r++;

        // ── Row B: Section sub-headers (row 10 in PQ FORMAT) ─────────────
        ws.Row(r).Height = 14;
        void Sub(int c1, int c2, string lbl, string bg)
        {
            ws.Range(r, c1, r, c2).Merge().FirstCell().Value = lbl;
            ws.Range(r, c1, r, c2).Style.Fill.BackgroundColor     = XLColor.FromHtml(bg);
            ws.Range(r, c1, r, c2).Style.Font.FontColor           = XLColor.White;
            ws.Range(r, c1, r, c2).Style.Font.Bold                = true;
            ws.Range(r, c1, r, c2).Style.Font.FontSize            = 8;
            ws.Range(r, c1, r, c2).Style.Alignment.Horizontal     = XLAlignmentHorizontalValues.Center;
            ws.Range(r, c1, r, c2).Style.Alignment.Vertical       = XLAlignmentVerticalValues.Center;
        }
        Sub(1,  3,  "Product Specs",    "#1E3A5F");
        Sub(4,  7,  "Metal & Weight",   "#2E5B9C");
        Sub(8,  9,  "Stone Specs",      "#0D5C3A");
        Sub(10, 10, "Chain",            "#5B3A8B");
        Sub(11, 12, "Clasp / Findings", "#7B4F1E");
        for (int m = 0; m < matCount; m++)
        {
            int sc = FIX + 1 + m * 8;
            ws.Range(r, sc, r, sc + 6).Merge().FirstCell().Value = "*Prices subject to change with gold rate fluctuation";
            ws.Range(r, sc, r, sc + 6).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF9C4");
            ws.Range(r, sc, r, sc + 6).Style.Font.FontColor       = XLColor.FromHtml("#7B4F00");
            ws.Range(r, sc, r, sc + 6).Style.Font.FontSize        = 7;
            ws.Range(r, sc, r, sc + 6).Style.Font.Italic          = true;
            ws.Range(r, sc, r, sc + 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }
        ws.Range(r, devStart, r, devStart + DEV_COLS - 1).Merge().FirstCell().Value = "1-Time Tooling (USD)";
        ws.Range(r, devStart, r, devStart + DEV_COLS - 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF9C4");
        ws.Range(r, devStart, r, devStart + DEV_COLS - 1).Style.Font.FontColor       = XLColor.FromHtml("#7B4F00");
        ws.Range(r, devStart, r, devStart + DEV_COLS - 1).Style.Font.FontSize        = 7;
        ws.Range(r, devStart, r, devStart + DEV_COLS - 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        r++;

        // ── Row C: Column headers (row 11 in PQ FORMAT) ───────────────────
        int headerRow = r;
        ws.Row(r).Height = 30;
        void ColH(int c, string lbl, string bg = "#1E3A5F")
        {
            ws.Cell(r, c).Value = lbl;
            ws.Cell(r, c).Style.Font.Bold                = true;
            ws.Cell(r, c).Style.Fill.BackgroundColor     = XLColor.FromHtml(bg);
            ws.Cell(r, c).Style.Font.FontColor           = XLColor.White;
            ws.Cell(r, c).Style.Alignment.Horizontal     = XLAlignmentHorizontalValues.Center;
            ws.Cell(r, c).Style.Alignment.Vertical       = XLAlignmentVerticalValues.Center;
            ws.Cell(r, c).Style.Alignment.WrapText       = true;
            ws.Cell(r, c).Style.Font.FontSize            = 8;
        }
        ColH(1,  "Sr");   ColH(2, "SKU");   ColH(3, "Image");
        ColH(4,  "Description",   "#2E5B9C");
        ColH(5,  "Metal Spec",    "#2E5B9C");
        ColH(6,  "Size",          "#2E5B9C");
        ColH(7,  "Wt/pc (g)",     "#2E5B9C");
        ColH(8,  "Stone Details", "#0D5C3A");
        ColH(9,  "Stone $/pc",    "#0D5C3A");
        ColH(10, "Chain $/pc",    "#5B3A8B");
        ColH(11, "Findings Type", "#7B4F1E");
        ColH(12, "Findings $/pc", "#7B4F1E");
        for (int m = 0; m < matCount; m++)
        {
            int    sc  = FIX + 1 + m * 8;
            string bg  = MatGroupColors[m % MatGroupColors.Length];
            for (int qi = 0; qi < 7; qi++)
                ColH(sc + qi, $"USD $/pc\n({qtys[qi]} Pcs)", bg);
        }
        string[] devLabels = { "CAD", "CAM", "Silicon\nMould", "Silver\nMaster", "Rubber\nMould", "Final\nDie", "Dev\nTotal $" };
        for (int d = 0; d < DEV_COLS; d++) ColH(devStart + d, devLabels[d], "#7B4F1E");
        r++;

        // ── Data rows ──────────────────────────────────────────────────────
        decimal exRate   = q.ExchangeRateINR > 0 ? q.ExchangeRateINR : 55m;
        var     laborLkp = labors.ToDictionary(lr => lr.MaterialType + "_" + lr.KaratLabel, lr => lr);

        int firstDataRow = r + 1;
        foreach (var l in q.Lines.OrderBy(x => x.Sequence))
        {
            r++;
            ws.Row(r).Height = 66;
            bool   even  = r % 2 == 0;
            string rowBg = even ? "#F5F5F5" : "#FFFFFF";

            for (int c = 1; c <= totalCols; c++)
                ws.Cell(r, c).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

            ws.Cell(r, 1).Value = l.Sequence;
            ws.Cell(r, 2).Value = l.DesignSKU;
            // col 3 = image, added below
            ws.Cell(r, 4).Value = l.Description;
            ws.Cell(r, 4).Style.Alignment.WrapText = true;
            ws.Cell(r, 5).Value = l.MetalSpec + (!string.IsNullOrEmpty(l.StoneSpec) ? " / " + l.StoneSpec : "");
            ws.Cell(r, 5).Style.Alignment.WrapText = true;
            ws.Cell(r, 6).Value = l.Size;
            ws.Cell(r, 7).Value = l.NetWeightGrams;
            ws.Cell(r, 7).Style.NumberFormat.Format = "0.000";

            string stoneText = !string.IsNullOrEmpty(l.StoneDetails) ? FormatStoneDetails(l.StoneDetails)
                             : !string.IsNullOrEmpty(l.StoneSpec)    ? l.StoneSpec
                             : "—";
            ws.Cell(r, 8).Value = stoneText;
            ws.Cell(r, 8).Style.Alignment.WrapText = true;
            if (l.StoneCostUSD > 0)
            {
                ws.Cell(r, 9).Value = l.StoneCostUSD;
                ws.Cell(r, 9).Style.NumberFormat.Format      = "$#,##0.0000";
                ws.Cell(r, 9).Style.Fill.BackgroundColor     = XLColor.FromHtml("#E3F2FD");
                ws.Cell(r, 9).Style.Font.Bold                = true;
            }
            else ws.Cell(r, 9).Value = "—";

            if (l.ChainCostUSD > 0)
            {
                ws.Cell(r, 10).Value = l.ChainCostUSD;
                ws.Cell(r, 10).Style.NumberFormat.Format      = "$#,##0.0000";
                ws.Cell(r, 10).Style.Fill.BackgroundColor     = XLColor.FromHtml("#F3E5F5");
                ws.Cell(r, 10).Style.Font.Bold                = true;
            }
            else ws.Cell(r, 10).Value = "—";

            ws.Cell(r, 11).Value = l.FindingsCostUSD > 0 ? "Clasp / Findings" : "—";
            if (l.FindingsCostUSD > 0)
            {
                ws.Cell(r, 12).Value = l.FindingsCostUSD;
                ws.Cell(r, 12).Style.NumberFormat.Format      = "$#,##0.0000";
                ws.Cell(r, 12).Style.Fill.BackgroundColor     = XLColor.FromHtml("#FFF8E1");
                ws.Cell(r, 12).Style.Font.Bold                = true;
            }
            else ws.Cell(r, 12).Value = "—";

            ws.Range(r, 1, r, FIX).Style.Fill.BackgroundColor = XLColor.FromHtml(rowBg);

            // ── Price matrix: metal + labour per material per qty tier ────
            if (cfg != null)
            {
                for (int m = 0; m < matCount; m++)
                {
                    int sc  = FIX + 1 + m * 8;
                    var mat = mats[m];
                    string key = mat.MaterialType + "_" + mat.KaratLabel;

                    if (!laborLkp.TryGetValue(key, out var labor))
                    {
                        ws.Range(r, sc, r, sc + 6).Merge().FirstCell().Value = "Rate N/A";
                        ws.Range(r, sc, r, sc + 6).Style.Font.FontColor      = XLColor.Gray;
                        ws.Range(r, sc, r, sc + 6).Style.Alignment.Horizontal= XLAlignmentHorizontalValues.Center;
                        continue;
                    }

                    decimal metalRate = mat.UseGoldRate
                        ? cfg.GoldRate24KPerGram * mat.KaratFactor
                        : mat.FixedRatePerGram;
                    decimal[] lb = {
                        labor.LaborQty3, labor.LaborQty6, labor.LaborQty15,
                        labor.LaborQty30, labor.LaborQty60, labor.LaborQty120, labor.LaborQty240 };
                    string cellBg = MatCellColors[m % MatCellColors.Length];

                    for (int qi = 0; qi < 7; qi++)
                    {
                        decimal laborWithLoss = lb[qi] * (1 + cfg.LaborLossPct / 100);
                        decimal metalLoss     = metalRate * (cfg.MetalLossPct / 100);
                        decimal inr           = (metalRate + laborWithLoss + metalLoss) * l.NetWeightGrams;
                        decimal usd           = inr / exRate;

                        int col = sc + qi;
                        ws.Cell(r, col).Value = usd;
                        ws.Cell(r, col).Style.NumberFormat.Format  = "$#,##0.00";
                        ws.Cell(r, col).Style.Font.Bold            = true;
                        ws.Cell(r, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        ws.Cell(r, col).Style.Fill.BackgroundColor = XLColor.FromHtml(cellBg);
                    }
                }
            }

            // ── Dev cost columns ──────────────────────────────────────────
            ws.Cell(r, devStart).Value     = l.CadChargesUSD;          ws.Cell(r, devStart).Style.NumberFormat.Format     = "#,##0.00";
            ws.Cell(r, devStart+1).Value   = l.CamChargesUSD;          ws.Cell(r, devStart+1).Style.NumberFormat.Format   = "#,##0.00";
            ws.Cell(r, devStart+2).Value   = l.SiliconMouldChargesUSD; ws.Cell(r, devStart+2).Style.NumberFormat.Format   = "#,##0.00";
            ws.Cell(r, devStart+3).Value   = l.SilverMasterChargesUSD; ws.Cell(r, devStart+3).Style.NumberFormat.Format   = "#,##0.00";
            ws.Cell(r, devStart+4).Value   = l.RubberMouldChargesUSD;  ws.Cell(r, devStart+4).Style.NumberFormat.Format   = "#,##0.00";
            ws.Cell(r, devStart+5).Value   = l.FinalDieChargesUSD;     ws.Cell(r, devStart+5).Style.NumberFormat.Format   = "#,##0.00";
            ws.Cell(r, devStart+6).Value   = l.MasterDevTotalUSD;      ws.Cell(r, devStart+6).Style.NumberFormat.Format   = "#,##0.00";
            ws.Cell(r, devStart+6).Style.Font.Bold = true;
            if (l.MasterDevTotalUSD > 0)
                ws.Cell(r, devStart+6).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF3CD");
            ws.Range(r, devStart, r, devStart + DEV_COLS - 1).Style.Fill.BackgroundColor = XLColor.FromHtml(rowBg);

            TryAddPicture(ws, r, 3, l.ImageUrl, webRootPath, 90, 84);
        }

        // ── Borders ───────────────────────────────────────────────────────
        if (r >= firstDataRow)
        {
            ws.Range(materialLabelRow, 1, r, totalCols).Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
            ws.Range(headerRow, 1, r, totalCols).Style.Border.InsideBorder = XLBorderStyleValues.Hair;
            for (int rr = materialLabelRow; rr <= r; rr++)
            {
                ws.Cell(rr, FIX + 1).Style.Border.LeftBorder = XLBorderStyleValues.Medium;
                if (devStart <= totalCols)
                    ws.Cell(rr, devStart).Style.Border.LeftBorder = XLBorderStyleValues.Medium;
            }
            for (int m = 1; m < matCount; m++)
            {
                int sc = FIX + 1 + m * 8;
                for (int rr = headerRow; rr <= r; rr++)
                    ws.Cell(rr, sc).Style.Border.LeftBorder = XLBorderStyleValues.Thin;
            }
        }

        // ── Totals ────────────────────────────────────────────────────────
        r += 2;
        TotalRow(ws, r, totalCols, "Sub Total (USD):", $"${q.SubTotalUSD:N2}"); r++;
        if (q.DiscountPct > 0) { TotalRow(ws, r, totalCols, $"Discount ({q.DiscountPct}%):", $"-${q.SubTotalUSD * q.DiscountPct / 100:N2}"); r++; }
        TotalRow(ws, r, totalCols, "TOTAL (USD):", $"${q.TotalValueUSD:N2}", bold: true);
        ws.Cell(r, totalCols).Style.Fill.BackgroundColor = XLColor.FromHtml(NavyHex);
        ws.Cell(r, totalCols).Style.Font.FontColor       = XLColor.White;
        r++;
        TotalRow(ws, r, totalCols, "Equivalent INR:", $"₹{q.TotalValueINR:N0}");
        r += 2;
        TermRow(ws, r, totalCols, "Payment Terms", q.PaymentTerms); r++;
        TermRow(ws, r, totalCols, "Delivery Terms", q.DeliveryTerms);
        if (!string.IsNullOrEmpty(q.Remarks)) { r++; TermRow(ws, r, totalCols, "Remarks", q.Remarks); }
        r += 2;
        MergeWrite(ws, r, 1, r, totalCols,
            "All prices in USD per piece (metal + labour only). Stone / Chain / Findings costs are shown separately in their own columns. Add them to the metal price for the true per-piece cost to client. Gold rate fluctuation may affect final pricing. DVN Group · Mumbai, India.");
        ws.Cell(r, 1).Style.Font.Italic    = true;
        ws.Cell(r, 1).Style.Font.FontSize  = 8;
        ws.Cell(r, 1).Style.Font.FontColor = XLColor.Gray;

        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.FitToPages(1, 0);
    }

    // ── Stone details formatting ────────────────────────────────────────
    // StoneDetails is stored as a JSON array, e.g.
    // [{"name":"CZ/Cubic Zirconia","shape":"Round","size":"1.5mm","color":"White/Clear / VVS - 1 \"E-F\"","unitCost":"0.05","qty":"20"}]
    // Convert it to a readable multi-line description for the Excel sheet.
    private static string FormatStoneDetails(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return "—";
        if (json.TrimStart()[0] != '[' && json.TrimStart()[0] != '{') return json;

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return json;

            var lines = new List<string>();
            foreach (var item in doc.RootElement.EnumerateArray())
            {
                string Get(string prop) => item.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String
                    ? v.GetString() ?? "" : "";

                string name     = Get("name");
                string shape    = Get("shape");
                string size     = Get("size");
                string color    = Get("color");
                string qty      = Get("qty");
                string unitCost = Get("unitCost");
                if (string.IsNullOrEmpty(name) && string.IsNullOrEmpty(shape) && string.IsNullOrEmpty(size)
                    && string.IsNullOrEmpty(color) && string.IsNullOrEmpty(qty) && string.IsNullOrEmpty(unitCost))
                    continue;

                var parts = new List<string>();
                if (!string.IsNullOrEmpty(name))  parts.Add(name);
                if (!string.IsNullOrEmpty(shape)) parts.Add(shape);
                if (!string.IsNullOrEmpty(size))  parts.Add(size);
                if (!string.IsNullOrEmpty(color)) parts.Add(color);

                string line = string.Join(" ", parts);
                if (!string.IsNullOrEmpty(qty))      line += $" — Qty: {qty}";
                if (!string.IsNullOrEmpty(unitCost)) line += $" @ ${unitCost}/pc";
                lines.Add(line);
            }
            return lines.Count > 0 ? string.Join("\n", lines) : "—";
        }
        catch
        {
            return json;
        }
    }

    // ── Image helpers ─────────────────────────────────────────────────

    private static void TryAddPicture(IXLWorksheet ws, int row, int col,
        string? imageUrl, string? webRootPath, int w, int h)
    {
        if (string.IsNullOrEmpty(imageUrl)) return;
        byte[]? data = null;
        if (!imageUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            if (webRootPath == null) return;
            var localPath = Path.Combine(webRootPath,
                imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(localPath)) data = File.ReadAllBytes(localPath);
        }
        else
        {
            try
            {
                using var client = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(5) };
                data = client.GetByteArrayAsync(imageUrl).GetAwaiter().GetResult();
            }
            catch { }
        }
        if (data == null || data.Length < 4) return;

        // ClosedXML only accepts JPEG/PNG — convert WebP (and any other format) to PNG via ImageSharp
        if (!IsPng(data) && !IsJpeg(data))
        {
            try
            {
                using var srcImg = SixLabors.ImageSharp.Image.Load(data);
                using var pngMs  = new MemoryStream();
                srcImg.Save(pngMs, new SixLabors.ImageSharp.Formats.Png.PngEncoder());
                data = pngMs.ToArray();
            }
            catch { return; }
        }
        try
        {
            using var ms = new MemoryStream(data);
            ws.AddPicture(ms).MoveTo(ws.Cell(row, col)).WithSize(w, h);
        }
        catch { }
    }

    private static bool IsJpeg(byte[] d) => d.Length >= 2 && d[0] == 0xFF && d[1] == 0xD8;
    private static bool IsPng(byte[] d)  => d.Length >= 4 && d[0] == 0x89 && d[1] == 0x50 && d[2] == 0x4E && d[3] == 0x47;

    // ── Shared formatting helpers ─────────────────────────────────────

    static void SetColumnWidths(IXLWorksheet ws, int[] widths)
    {
        for (int i = 0; i < widths.Length; i++)
            ws.Column(i + 1).Width = widths[i];
    }

    static void MergeWrite(IXLWorksheet ws, int r1, int c1, int r2, int c2, string text)
        => ws.Range(r1, c1, r2, c2).Merge().FirstCell().Value = text;

    static void StyleHeader(IXLWorksheet ws, int r1, int c1, int r2, int c2, double fontSize, bool bold, bool light = false)
    {
        var rng  = ws.Range(r1, c1, r2, c2);
        var cell = rng.FirstCell();
        rng.Style.Fill.BackgroundColor  = light ? XLColor.FromHtml("#2E5B9C") : XLColor.FromHtml("#1E3A5F");
        cell.Style.Font.FontColor       = XLColor.White;
        cell.Style.Font.Bold            = bold;
        cell.Style.Font.FontSize        = fontSize;
        cell.Style.Font.Italic          = !bold;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        cell.Style.Alignment.Vertical   = XLAlignmentVerticalValues.Center;
        rng.Style.Alignment.Horizontal  = XLAlignmentHorizontalValues.Center;
        ws.Row(r1).Height = bold ? 28 : 18;
    }

    static void LabelValue(IXLWorksheet ws, int r, int c, string label, string value, bool boldValue = false)
    {
        ws.Cell(r, c).Value = label;
        ws.Cell(r, c).Style.Font.Bold      = true;
        ws.Cell(r, c).Style.Font.FontColor = XLColor.FromHtml("#555555");
        ws.Cell(r, c + 1).Value = value;
        if (boldValue) ws.Cell(r, c + 1).Style.Font.Bold = true;
    }

    static void TotalRow(IXLWorksheet ws, int r, int totalCols, string label, string value, bool bold = false)
    {
        ws.Cell(r, totalCols - 1).Value = label;
        ws.Cell(r, totalCols - 1).Style.Font.Bold = bold;
        ws.Cell(r, totalCols - 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        ws.Cell(r, totalCols).Value = value;
        ws.Cell(r, totalCols).Style.Font.Bold = bold;
        ws.Cell(r, totalCols).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
    }

    static void TermRow(IXLWorksheet ws, int r, int totalCols, string label, string? value)
    {
        ws.Cell(r, 1).Value = label + ":";
        ws.Cell(r, 1).Style.Font.Bold = true;
        ws.Range(r, 2, r, totalCols).Merge().FirstCell().Value = value ?? "";
    }

    static byte[] ToBytes(XLWorkbook wb)
    {
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}
