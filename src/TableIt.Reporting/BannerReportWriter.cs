using NPOI.XWPF.UserModel;
using TableIt.Core;
using TableIt.Core.Models;
using TableIt.Core.Tabulation;

namespace TableIt.Reporting;

/// <summary>
/// Writes banner tables as .docx, built directly as an NPOI document tree (XWPF) instead of
/// driving Word's WordBasic cursor API the way banner.Frm does. Numbers (including
/// significance letters) match the legacy report exactly — see the ground-truth tests in
/// TabulationEngineTests. Page setup, fonts, table header structure (group-letter row, merged
/// top-label row, underscore rule rows, right-aligned data cells) are matched against a real
/// legacy report ("Banner 1.docx") rather than guessed — see the doc comments on
/// <see cref="SetLandscape"/> and <see cref="WriteQuestionTable"/>. Table of contents is still
/// not ported.
/// </summary>
public static class BannerReportWriter
{
    /// <summary>Writes a single question's table — kept for the vertical-slice call sites/tests.</summary>
    public static void Write(string outputPath, string reportTitle, Question question, IReadOnlyList<Banner> banners, TabulationResult result, string? footnote = null, int aColumn = 1)
    {
        using var doc = new XWPFDocument();
        SetLandscape(doc);
        WriteTitle(doc, reportTitle);
        WriteFootnote(doc, footnote);
        WriteQuestionTable(doc, question, banners, result, statLabelsByRow: null, meanStatLabels: null, aColumn);
        using var stream = File.Create(outputPath);
        doc.Write(stream);
    }

    /// <summary>
    /// Writes every tabulatable question in <paramref name="questions"/> against
    /// <paramref name="banners"/> into one document, computing significance letters the same
    /// way banner.Frm does: CalcPropDiffStat once per response/net row (if the question has
    /// PropDiffCol/PropDiff on) and CalcMeanDiffStat once per question (if MeanDiff is on).
    /// Questions missing from the data file (DataStartIndex &lt; 0) are skipped.
    /// </summary>
    public static void WriteFullReport(
        string outputPath,
        string reportTitle,
        IReadOnlyList<Question> questions,
        IReadOnlyList<Banner> banners,
        TabulationContext ctx,
        int aColumn,
        string? footnote = null,
        bool includeBannerSummary = false,
        bool bannerSummaryPercent = true)
    {
        using var doc = new XWPFDocument();
        SetLandscape(doc);
        WriteTitle(doc, reportTitle);
        WriteFootnote(doc, footnote);

        var groups = BannerGroupBuilder.Build(banners, aColumn);
        var first = true;

        foreach (var question in questions)
        {
            if (!ctx.DataIndexByQid.ContainsKey(question.Qid))
            {
                continue;
            }

            if (!first)
            {
                var pageBreak = doc.CreateParagraph().CreateRun();
                pageBreak.AddBreak(BreakType.PAGE);
            }
            first = false;

            var baseFilter = TabulationEngine.EvaluateBaseFilter(ctx, question);
            var bannerMembership = TabulationEngine.EvaluateBannerMembership(ctx, banners);
            var result = question.QType == 0
                ? TabulationEngine.CountSingleResponse(ctx, question, banners, bannerMembership, baseFilter)
                : TabulationEngine.CountMultiResponse(ctx, question, banners, bannerMembership, baseFilter);

            Dictionary<int, string[]>? statLabelsByRow = null;
            if (question.PropDiffCol || question.PropDiff)
            {
                var basearray = BaseArrayBuilder.Build(question, banners, result.CountArray, result.Responses.Count);
                statLabelsByRow = BuildPropDiffLabels(question, banners, groups, result, basearray, aColumn);
            }

            string[]? meanStatLabels = null;
            if (question.MeanDiff && question.ShowMean)
            {
                var mutableBanners = banners.ToList();
                SignificanceTesting.CalcMeanDiffStat(question, result.Responses, mutableBanners, groups, result.CountArray, result.StatArray, aColumn);
                meanStatLabels = mutableBanners.Select(b => b.StatLabel).ToArray();
            }

            WriteQuestionTable(doc, question, banners, result, statLabelsByRow, meanStatLabels, aColumn);
        }

        if (includeBannerSummary)
        {
            if (!first)
            {
                doc.CreateParagraph().CreateRun().AddBreak(BreakType.PAGE);
            }

            var bannerMembership = TabulationEngine.EvaluateBannerMembership(ctx, banners);
            WriteBannerSummary(doc, banners, bannerMembership, ctx.Weights, bannerSummaryPercent);
        }

        using var stream = File.Create(outputPath);
        doc.Write(stream);
    }

    /// <summary>
    /// Ported from banner.Frm's addbansum: one table, built once, cross-tabulating the banner's
    /// own columns against each other (see BannerSummaryCalculator's doc comment) — not a
    /// per-question rollup.
    /// </summary>
    private static void WriteBannerSummary(XWPFDocument doc, IReadOnlyList<Banner> banners, bool[][] bannerMembership, IReadOnlyList<double> weights, bool percent)
    {
        var heading = doc.CreateParagraph();
        SetSingleSpacing(heading);
        var headingRun = heading.CreateRun();
        headingRun.IsBold = true;
        headingRun.FontFamily = BodyFont;
        headingRun.FontSize = HeadingFontSize;
        headingRun.SetText("Banner Summary");

        var counts = BannerSummaryCalculator.ComputeCounts(banners, bannerMembership, weights);
        var displayRows = BannerSummaryCalculator.BuildDisplayRows(banners);

        var table = doc.CreateTable(rows: 2 + displayRows.Count, cols: 1 + banners.Count);
        SetTableLayout(table, banners.Count);

        SetCell(table, 0, 0, "");
        for (var col = 0; col < banners.Count; col++)
        {
            SetCell(table, 0, col + 1, banners[col].CtLabel, align: ParagraphAlignment.CENTER);
        }

        SetCell(table, 1, 0, "BASE");
        for (var col = 0; col < banners.Count; col++)
        {
            SetCell(table, 1, col + 1, FormatCount(counts[0, col]), align: ParagraphAlignment.RIGHT);
        }

        for (var r = 0; r < displayRows.Count; r++)
        {
            var displayRow = displayRows[r];
            var tableRow = 2 + r;
            SetCell(table, tableRow, 0, displayRow.Label);
            if (displayRow.BannerColumnIndex is not { } bannerRow)
            {
                continue; // Group header row: label only, no values.
            }

            for (var col = 0; col < banners.Count; col++)
            {
                var text = percent
                    ? FormatPercentage(BannerSummaryCalculator.PercentOf(counts, bannerRow + 1, col))
                    : FormatCount(counts[bannerRow + 1, col]);
                SetCell(table, tableRow, col + 1, text, align: ParagraphAlignment.RIGHT);
            }
        }
    }

    private static Dictionary<int, string[]> BuildPropDiffLabels(
        Question question,
        IReadOnlyList<Banner> banners,
        IList<Core.Models.BannerGroup> groups,
        TabulationResult result,
        double[] basearray,
        int aColumn)
    {
        var labelsByRow = new Dictionary<int, string[]>();
        var mutableBanners = banners.ToList();

        void CaptureRow(int countRow)
        {
            SignificanceTesting.CalcPropDiffStat(question, mutableBanners, groups, result.CountArray, basearray, countRow, aColumn);
            labelsByRow[countRow] = mutableBanners.Select(b => b.StatLabel).ToArray();
        }

        for (var j = 0; j < result.Responses.Count; j++)
        {
            CaptureRow(j + 1 + TabulationConstants.Counters);
        }

        for (var n = 0; n < result.Nets.Count; n++)
        {
            CaptureRow(result.Responses.Count + 1 + TabulationConstants.Counters + n);
        }

        return labelsByRow;
    }

    /// <summary>
    /// Matches the real legacy report's page setup: US Legal landscape (14in x 8.5in — wider
    /// than plain Letter landscape) with 0.5in margins on all sides, confirmed against
    /// "Banner 1.docx"'s Section.PageSetup (Orientation=landscape, PageWidth=1008pt=14in,
    /// PageHeight=612pt=8.5in, margins=36pt=0.5in) via Word COM.
    /// </summary>
    private static void SetLandscape(XWPFDocument doc)
    {
        var body = doc.Document.body;
        var sectPr = body.IsSetSectPr() ? body.sectPr : body.AddNewSectPr();
        var pageSize = sectPr.IsSetPgSz() ? sectPr.pgSz : sectPr.AddNewPgSz();
        pageSize.w = PageWidthTwips;
        pageSize.h = PageHeightTwips;
        pageSize.orient = NPOI.OpenXmlFormats.Wordprocessing.ST_PageOrientation.landscape;

        var margins = sectPr.pgMar;
        margins.left = PageMarginTwips;
        margins.right = PageMarginTwips;
        margins.top = PageMarginTwips;
        margins.bottom = PageMarginTwips;
    }

    private const ulong PageWidthTwips = 20160; // 14in (US Legal landscape)
    private const ulong PageHeightTwips = 12240; // 8.5in
    private const ulong PageMarginTwips = 720; // 0.5in
    private const int UsableWidthTwips = (int)(PageWidthTwips - 2 * PageMarginTwips);

    // Column widths taken verbatim from "Banner 1.docx"'s tblGrid (label 4248, the leading
    // Total column 720, each remaining banner column 706). The legacy table does NOT stretch to
    // fill the page — narrow banners just leave whitespace on the right — so these are ceilings,
    // only shrunk when there are too many columns to otherwise fit.
    private const int LabelColumnWidthTwips = 4248;
    private const int FirstDataColumnWidthTwips = 720;
    private const int DataColumnWidthTwips = 706;

    private const string BodyFont = "Times New Roman";
    private const double BodyFontSize = 8;
    private const double RuleFontSize = 10; // the underscore-rule rows render a size larger, matching the legacy report
    private const double HeadingFontSize = 12;

    /// <summary>
    /// Table-level layout matched to "Banner 1.docx"'s tblPr: fixed layout with explicit column
    /// widths (without these Word auto-fits to content and lets the table run off the page),
    /// 108-twip table indent, zero left/right cell margins, and — critically — <b>no borders</b>.
    /// NPOI's <c>CreateTable</c> adds a full single-line grid (top/left/bottom/right/insideH/
    /// insideV) by default, which is where the unwanted gridlines came from; the legacy report
    /// has no tblBorders at all and draws its only rules via per-cell tcBorders on the two
    /// header rows (see <see cref="SetHeaderRule"/>).
    /// </summary>
    private static void SetTableLayout(XWPFTable table, int numDataColumns)
    {
        var ctTbl = table.GetCTTbl();
        var tblPr = ctTbl.tblPr ?? ctTbl.AddNewTblPr();

        tblPr.tblBorders = null;

        var layout = tblPr.tblLayout ?? tblPr.AddNewTblLayout();
        layout.type = NPOI.OpenXmlFormats.Wordprocessing.ST_TblLayoutType.@fixed;

        tblPr.tblInd = new NPOI.OpenXmlFormats.Wordprocessing.CT_TblWidth
        {
            w = "108",
            type = NPOI.OpenXmlFormats.Wordprocessing.ST_TblWidth.dxa,
        };

        var cellMargins = tblPr.tblCellMar ?? tblPr.AddNewTblCellMar();
        cellMargins.left = new NPOI.OpenXmlFormats.Wordprocessing.CT_TblWidth { w = "0", type = NPOI.OpenXmlFormats.Wordprocessing.ST_TblWidth.dxa };
        cellMargins.right = new NPOI.OpenXmlFormats.Wordprocessing.CT_TblWidth { w = "0", type = NPOI.OpenXmlFormats.Wordprocessing.ST_TblWidth.dxa };

        var widths = ComputeColumnWidths(numDataColumns);

        // Setting table.Width makes NPOI emit tblW with type="pct" (so 18720 was being read as
        // 374%); the legacy table uses type="auto" with the real widths carried by tblGrid/tcW.
        var tblW = tblPr.tblW ?? tblPr.AddNewTblW();
        tblW.w = "0";
        tblW.type = NPOI.OpenXmlFormats.Wordprocessing.ST_TblWidth.auto;

        // doc.CreateTable(...) already populates tblGrid with its own default-width columns —
        // clear those first, or the new columns just get appended on top, doubling the total
        // declared width.
        var grid = ctTbl.tblGrid ?? ctTbl.AddNewTblGrid();
        grid.gridCol.Clear();
        foreach (var w in widths)
        {
            var col = grid.AddNewGridCol();
            col.w = (ulong)w;
        }

        foreach (var row in table.Rows)
        {
            for (var c = 0; c < widths.Length && c < row.GetTableCells().Count; c++)
            {
                SetCellWidth(row.GetCell(c), widths[c]);
            }
        }
    }

    private static int[] ComputeColumnWidths(int numDataColumns)
    {
        if (numDataColumns <= 0)
        {
            return [LabelColumnWidthTwips];
        }

        var labelWidth = LabelColumnWidthTwips;
        var firstWidth = FirstDataColumnWidthTwips;
        var dataWidth = DataColumnWidthTwips;

        int Total() => labelWidth + firstWidth + dataWidth * (numDataColumns - 1);

        if (Total() > UsableWidthTwips)
        {
            dataWidth = Math.Max(300, (UsableWidthTwips - labelWidth) / numDataColumns);
            firstWidth = dataWidth;
            if (Total() > UsableWidthTwips)
            {
                labelWidth = Math.Max(1200, UsableWidthTwips - dataWidth * numDataColumns);
            }
        }

        return new[] { labelWidth, firstWidth }
            .Concat(Enumerable.Repeat(dataWidth, numDataColumns - 1))
            .ToArray();
    }

    private static void SetCellWidth(XWPFTableCell cell, int width)
    {
        var tcPr = cell.GetCTTc().tcPr ?? cell.GetCTTc().AddNewTcPr();
        var tcW = tcPr.tcW ?? tcPr.AddNewTcW();
        tcW.w = width.ToString();
        tcW.type = NPOI.OpenXmlFormats.Wordprocessing.ST_TblWidth.dxa;
    }

    /// <summary>
    /// The legacy report's only ruled line: a single bottom border across the group-letter row
    /// and a matching top border across the CtLabel row beneath it.
    /// </summary>
    private static void SetHeaderRule(XWPFTable table, int row, bool bottom)
    {
        foreach (var cell in table.GetRow(row).GetTableCells())
        {
            var tcPr = cell.GetCTTc().tcPr ?? cell.GetCTTc().AddNewTcPr();
            var borders = tcPr.tcBorders ?? tcPr.AddNewTcBorders();
            var border = new NPOI.OpenXmlFormats.Wordprocessing.CT_Border
            {
                val = NPOI.OpenXmlFormats.Wordprocessing.ST_Border.single,
                sz = 4,
                space = 0,
                color = "auto",
            };

            if (bottom)
            {
                borders.bottom = border;
            }
            else
            {
                borders.top = border;
            }
        }
    }

    private static void WriteTitle(XWPFDocument doc, string reportTitle)
    {
        // The legacy title line is plain Normal-style text (bold, 12pt, Times New Roman) — not
        // Word's built-in "Title" style, which renders very differently from what's in the real
        // report.
        var title = doc.CreateParagraph();
        SetSingleSpacing(title);
        var run = title.CreateRun();
        run.IsBold = true;
        run.FontFamily = BodyFont;
        run.FontSize = HeadingFontSize;
        run.SetText(reportTitle);
    }

    /// <summary>
    /// Ported in spirit, not in exact placement: customfootnotes.Frm feeds one free-text
    /// footnote into the whole report (Qsetup.txtfootnotes), not into any one question's
    /// binary record — .qst has no per-question footnote field to begin with — so this takes
    /// it as a per-run input rather than something stored on Question, and prints it once under
    /// the title rather than wherever the legacy WordBasic code happened to place it.
    /// </summary>
    private static void WriteFootnote(XWPFDocument doc, string? footnote)
    {
        if (string.IsNullOrWhiteSpace(footnote))
        {
            return;
        }

        var paragraph = doc.CreateParagraph();
        SetSingleSpacing(paragraph);
        var run = paragraph.CreateRun();
        run.IsItalic = true;
        run.FontFamily = BodyFont;
        run.FontSize = BodyFontSize;
        run.SetText(footnote);
    }

    /// <summary>
    /// Header row layout and cell styling matched directly against "Banner 1.docx" via Word COM
    /// (no bold anywhere in the table, Times New Roman 8pt body / 10pt on the two underscore
    /// "rule" rows, data values right-aligned rather than centered):
    /// <code>
    /// row 0: group letters (A, B, C…) — merged per contiguous-CtLabel group, but ONLY for
    ///        groups BannerGroupBuilder would also assign a significance-test letter to (more
    ///        than one column, at/after aColumn) — a lone column like "Total" gets no letter.
    /// row 1: CtLabel ("Total", "Cell", "Brand Used"…) — merged the same way as row 0.
    /// row 2: an underscore rule, merged the same way, longer for wider merged spans.
    /// row 3: ClLabel ("TKA Cell", "SF Cell"…) — one per column, not merged.
    /// row 4: "(%)" — one per column.
    /// row 5: a short underscore rule — one per column, not merged.
    /// row 6: "Base" and its counts.
    /// </code>
    /// </summary>
    private static void WriteQuestionTable(
        XWPFDocument doc,
        Question question,
        IReadOnlyList<Banner> banners,
        TabulationResult result,
        Dictionary<int, string[]>? statLabelsByRow,
        string[]? meanStatLabels,
        int aColumn)
    {
        var heading = doc.CreateParagraph();
        SetSingleSpacing(heading);
        var headingRun = heading.CreateRun();
        headingRun.IsBold = true;
        headingRun.FontFamily = BodyFont;
        headingRun.FontSize = HeadingFontSize;
        headingRun.SetText($"{question.Qid}: {question.QText}");

        // The reference report puts one empty 8pt line between the question heading and its
        // table.
        var spacer = doc.CreateParagraph();
        SetSingleSpacing(spacer);
        var spacerRun = spacer.CreateRun();
        spacerRun.FontFamily = BodyFont;
        spacerRun.FontSize = BodyFontSize;

        // 7 header rows + one blank spacer row between Base and the first data row.
        const int headerRows = 8;
        var dataRowCount = result.Responses.Count + result.Nets.Count;
        var hasLetterRows = statLabelsByRow is { Count: > 0 };
        var meanRows = question.ShowMean ? (meanStatLabels is not null ? 2 : 1) : 0;
        var topBoxRows = question.TopBox > 0 ? 1 : 0;
        var bottomBoxRows = question.BottomBox > 0 ? 1 : 0;
        var totalRows = headerRows + (hasLetterRows ? dataRowCount * 2 : dataRowCount) + topBoxRows + bottomBoxRows + meanRows;

        var table = doc.CreateTable(rows: totalRows, cols: 1 + banners.Count);
        SetTableLayout(table, banners.Count);

        var ctLabelGroups = GroupByCtLabel(banners);

        // Significance letters are one per column (A, B, C… assigned left to right from
        // BannerFile.AColumn onward, matching the legacy Chr(65 + column - LetterStart)
        // arithmetic) — NOT one per CtLabel group. Columns before AColumn (typically "Total")
        // get no letter.
        SetCell(table, 0, 0, "");
        for (var col = 0; col < banners.Count; col++)
        {
            var columnNumber = col + 1;
            var letter = columnNumber >= aColumn ? ((char)('A' + columnNumber - aColumn)).ToString() : "";
            SetCell(table, 0, columnNumber, letter, align: ParagraphAlignment.CENTER);
        }
        SetHeaderRule(table, 0, bottom: true);

        SetCell(table, 1, 0, "");
        foreach (var (start, end, ctLabel) in ctLabelGroups)
        {
            SetMergedCell(table, 1, start, end, ctLabel, align: ParagraphAlignment.CENTER);
        }
        SetHeaderRule(table, 1, bottom: false);

        SetCell(table, 2, 0, "");
        foreach (var (start, end, _) in ctLabelGroups)
        {
            var underscores = new string('_', Math.Max(6, (end - start + 1) * 6));
            SetMergedCell(table, 2, start, end, underscores, align: ParagraphAlignment.CENTER, fontSize: RuleFontSize);
        }

        SetCell(table, 3, 0, "");
        SetCell(table, 4, 0, "");
        SetCell(table, 5, 0, "");
        SetCell(table, 6, 0, "Base (Question)");
        SetCell(table, 7, 0, "");
        for (var col = 0; col < banners.Count; col++)
        {
            SetCell(table, 3, col + 1, banners[col].ClLabel, align: ParagraphAlignment.CENTER);
            SetCell(table, 4, col + 1, "(%)", align: ParagraphAlignment.CENTER);
            SetCell(table, 5, col + 1, "_____", align: ParagraphAlignment.CENTER, fontSize: RuleFontSize);
            SetCell(table, 6, col + 1, FormatCount(result.CountArray[6, col]), align: ParagraphAlignment.RIGHT);
            SetCell(table, 7, col + 1, "", align: ParagraphAlignment.RIGHT);
        }

        // Question.DisplayOrder: 0 = definition order, 1 = highest-to-lowest, 2 = lowest-to-highest
        // (ranked by the Total column) — see ResponseDisplayOrder.
        var orderedResponseIndices = ResponseDisplayOrder.Order(result.Responses, result.CountArray, question.DisplayOrder);

        var row = headerRows;
        foreach (var j in orderedResponseIndices)
        {
            var countRow = j + 1 + TabulationConstants.Counters;
            row = WriteDataRow(table, row, result.Responses[j].RespText, result, countRow, statLabelsByRow);
        }

        for (var n = 0; n < result.Nets.Count; n++)
        {
            var countRow = result.Responses.Count + 1 + TabulationConstants.Counters + n;
            row = WriteDataRow(table, row, result.Nets[n].NetText.Trim(), result, countRow, statLabelsByRow);
        }

        // TopBox/BottomBox: the entire "question groups" feature (frmGroup.frm) is just batch-setting
        // these two counts (plus DisplayOrder/Percent/base filter/stat flags) onto every question in a
        // named group — there's no separate group-level table (see TopBottomBoxCalculator's doc comment).
        if (question.TopBox > 0)
        {
            row = WriteSummaryRow(table, row, $"Top {question.TopBox} box", banners.Count, col =>
                TopBottomBoxCalculator.SumTopBoxPercent(orderedResponseIndices, result.CountArray, col, question.TopBox));
        }

        if (question.BottomBox > 0)
        {
            row = WriteSummaryRow(table, row, $"Bottom {question.BottomBox} box", banners.Count, col =>
                TopBottomBoxCalculator.SumBottomBoxPercent(orderedResponseIndices, result.CountArray, col, question.BottomBox));
        }

        if (question.ShowMean)
        {
            SetCell(table, row, 0, "Mean");
            for (var col = 0; col < banners.Count; col++)
            {
                SetCell(table, row, col + 1, result.StatArray[1, col].ToString("0.00"), align: ParagraphAlignment.RIGHT);
            }
            row++;

            if (meanStatLabels is not null)
            {
                SetCell(table, row, 0, "");
                for (var col = 0; col < banners.Count; col++)
                {
                    SetCell(table, row, col + 1, meanStatLabels[col], align: ParagraphAlignment.CENTER);
                }
            }
        }
    }

    /// <summary>Contiguous runs of banner columns sharing the same CtLabel, 1-based like BannerGroupBuilder's columns — including single-column runs (e.g. "Total"), unlike BannerGroupBuilder which drops those since they can't carry a significance letter.</summary>
    private static List<(int Start, int End, string CtLabel)> GroupByCtLabel(IReadOnlyList<Banner> banners)
    {
        var result = new List<(int, int, string)>();
        var runStart = 1;

        for (var i = 0; i < banners.Count; i++)
        {
            var isLastInRun = i == banners.Count - 1 || banners[i + 1].CtLabel != banners[i].CtLabel;
            if (!isLastInRun)
            {
                continue;
            }

            result.Add((runStart, i + 1, banners[i].CtLabel));
            runStart = i + 2;
        }

        return result;
    }

    private static int WriteDataRow(
        XWPFTable table,
        int row,
        string label,
        TabulationResult result,
        int countRow,
        Dictionary<int, string[]>? statLabelsByRow)
    {
        SetCell(table, row, 0, label);
        for (var col = 0; col < result.CountArray.GetLength(1); col++)
        {
            var validTotal = result.CountArray[6, col];
            var percentage = validTotal > 0 ? result.CountArray[countRow, col] / validTotal * 100 : 0;
            SetCell(table, row, col + 1, FormatPercentage(percentage), align: ParagraphAlignment.RIGHT);
        }
        row++;

        if (statLabelsByRow is not null && statLabelsByRow.TryGetValue(countRow, out var labels))
        {
            SetCell(table, row, 0, "");
            for (var col = 0; col < labels.Length; col++)
            {
                SetCell(table, row, col + 1, labels[col], align: ParagraphAlignment.CENTER);
            }
            row++;
        }

        return row;
    }

    private static int WriteSummaryRow(XWPFTable table, int row, string label, int numColumns, Func<int, double> percentageForColumn)
    {
        SetCell(table, row, 0, label);
        for (var col = 0; col < numColumns; col++)
        {
            SetCell(table, row, col + 1, FormatPercentage(percentageForColumn(col)), align: ParagraphAlignment.RIGHT);
        }

        return row + 1;
    }

    private static string FormatCount(double value) => value.ToString("0");

    private static string FormatPercentage(double value) => value.ToString("0") + "%";

    private static void SetCell(XWPFTable table, int row, int col, string text, bool bold = false, ParagraphAlignment align = ParagraphAlignment.LEFT, double fontSize = BodyFontSize)
    {
        var cell = table.GetRow(row).GetCell(col);
        cell.RemoveParagraph(0);
        var paragraph = cell.AddParagraph();
        paragraph.Alignment = align;
        SetSingleSpacing(paragraph);

        var run = paragraph.CreateRun();
        run.IsBold = bold;
        run.FontFamily = BodyFont;
        run.FontSize = fontSize;
        run.SetText(text);
    }

    /// <summary>
    /// Pins a paragraph to zero space-before/space-after and single line spacing. NPOI writes no
    /// styles.xml at all, so without this every paragraph inherits Word's own built-in defaults
    /// (8pt space-after, 1.08 line spacing) — which is what made the generated tables far more
    /// loosely spaced than the legacy report, whose Normal style specifies no spacing at all.
    /// </summary>
    private static void SetSingleSpacing(XWPFParagraph paragraph)
    {
        var pPr = paragraph.GetCTP().pPr ?? paragraph.GetCTP().AddNewPPr();
        var spacing = pPr.spacing ?? pPr.AddNewSpacing();
        spacing.before = 0;
        spacing.after = 0;
        spacing.line = "240"; // 240 twentieths of a point = single
        spacing.lineRule = NPOI.OpenXmlFormats.Wordprocessing.ST_LineSpacingRule.auto;
    }

    /// <summary>
    /// Writes <paramref name="text"/> spanning <paramref name="startCol"/>..<paramref name="endCol"/>
    /// (inclusive) as a horizontally merged region — the CtLabel and rule header rows.
    /// The reference report expresses these merges with <c>gridSpan</c> (which absorbs the
    /// trailing cells) while this uses <c>hMerge</c> (which keeps them as continuation cells);
    /// the two render identically in Word, and hMerge avoids mutating the row's cell collection
    /// mid-build, which the fixed column-width pass depends on staying stable.
    /// </summary>
    private static void SetMergedCell(XWPFTable table, int row, int startCol, int endCol, string text, ParagraphAlignment align, double fontSize = BodyFontSize)
    {
        SetCell(table, row, startCol, text, align: align, fontSize: fontSize);

        if (endCol <= startCol)
        {
            return;
        }

        var tableRow = table.GetRow(row);
        var firstTc = tableRow.GetCell(startCol).GetCTTc();
        var firstTcPr = firstTc.tcPr ?? firstTc.AddNewTcPr();
        firstTcPr.AddNewHMerge().val = NPOI.OpenXmlFormats.Wordprocessing.ST_Merge.restart;

        for (var c = startCol + 1; c <= endCol; c++)
        {
            SetCell(table, row, c, "", align: align, fontSize: fontSize);
            var tc = tableRow.GetCell(c).GetCTTc();
            var tcPr = tc.tcPr ?? tc.AddNewTcPr();
            tcPr.AddNewHMerge().val = NPOI.OpenXmlFormats.Wordprocessing.ST_Merge.@continue;
        }
    }
}
