using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using NPOI.XDDF.UserModel.Chart;

namespace TableIt.Reporting.Mtm;

/// <summary>
/// Ported from frmMTMOutput.frm's Excel chart output: a single XY-scatter-with-lines chart,
/// one series per line/brand. Built as a native XSSF chart (NPOI's XDDF chart API) instead of
/// driving a live Excel.Application. Two known simplifications versus the legacy output:
/// (1) the legacy app distinguishes series by line dash pattern (solid/dot/dash/...) rather
/// than color — NPOI 2.8's XDDFShapeProperties has no supported way to set a preset dash on a
/// series line short of hand-building the underlying CT_LineProperties XML, which wasn't worth
/// the added fragility for a cosmetic difference, so series here use Excel's default per-series
/// coloring instead; (2) the legacy app hand-draws axis tick marks, scale-point labels, and
/// vertical marker lines directly onto the chart canvas via Shapes.AddLabel/AddLine, which has
/// no equivalent in a file-format-level chart API and is not reproduced. There's no sample MTM
/// project or Excel output in the real sample data to validate numbers against, unlike the rest
/// of this port — this is a best-effort structural translation of frmMTMOutput.frm's chart calls.
/// </summary>
public static class MtmChartWriter
{
    /// <summary>Convenience overload taking TableIt.Core.Tabulation.Mtm.MtmPlotCalculator's output directly.</summary>
    public static void Write(
        string outputPath,
        string chartTitle,
        string xAxisTitle,
        string yAxisTitle,
        IReadOnlyList<Core.Tabulation.Mtm.MtmComputedLine> computedLines)
    {
        var series = computedLines.Select(l => new MtmSeries(l.Caption, l.XValues, l.YValues)).ToList();
        Write(outputPath, chartTitle, xAxisTitle, yAxisTitle, series);
    }

    public static void Write(string outputPath, string chartTitle, string xAxisTitle, string yAxisTitle, IReadOnlyList<MtmSeries> series)
    {
        using var workbook = new XSSFWorkbook();
        var dataSheet = workbook.CreateSheet("Data");
        WriteDataRows(dataSheet, series);

        var chartSheet = (XSSFSheet)workbook.CreateSheet("Chart");
        var drawing = (XSSFDrawing)chartSheet.CreateDrawingPatriarch();
        var anchor = drawing.CreateAnchor(0, 0, 0, 0, 0, 0, 20, 40);
        var chart = drawing.CreateChart(anchor);
        chart.SetTitleText(chartTitle);
        chart.TitleOverlay = false;

        var xAxis = chart.CreateCategoryAxis(AxisPosition.Bottom);
        xAxis.SetTitle(xAxisTitle);
        var yAxis = chart.CreateValueAxis(AxisPosition.Left);
        yAxis.SetTitle(yAxisTitle);

        var chartData = (XDDFScatterChartData<double, double>)chart.CreateData<double, double>(ChartTypes.SCATTER, xAxis, yAxis);

        for (var i = 0; i < series.Count; i++)
        {
            var s = series[i];
            var rowCount = s.XValues.Length;
            var xRef = new NPOI.SS.Util.CellRangeAddress(1, rowCount, i * 3, i * 3);
            var yRef = new NPOI.SS.Util.CellRangeAddress(1, rowCount, i * 3 + 1, i * 3 + 1);

            var xValues = XDDFDataSourcesFactory.FromNumericCellRange(dataSheet, xRef);
            var yValues = XDDFDataSourcesFactory.FromNumericCellRange(dataSheet, yRef);
            var seriesData = (XDDFScatterChartData<double, double>.Series)chartData.AddSeries(xValues, yValues);
            seriesData.SetTitle(s.Name, null);
            seriesData.SetSmooth(false);
        }

        chart.Plot(chartData);

        using var stream = File.Create(outputPath);
        workbook.Write(stream);
    }

    private static void WriteDataRows(ISheet sheet, IReadOnlyList<MtmSeries> series)
    {
        var header = sheet.CreateRow(0);
        for (var i = 0; i < series.Count; i++)
        {
            header.CreateCell(i * 3).SetCellValue(series[i].Name + " (time)");
            header.CreateCell(i * 3 + 1).SetCellValue(series[i].Name + " (%)");
        }

        var maxRows = series.Count == 0 ? 0 : series.Max(s => s.XValues.Length);
        for (var r = 0; r < maxRows; r++)
        {
            var row = sheet.CreateRow(r + 1);
            for (var i = 0; i < series.Count; i++)
            {
                if (r >= series[i].XValues.Length)
                {
                    continue;
                }

                row.CreateCell(i * 3).SetCellValue(series[i].XValues[r]);
                row.CreateCell(i * 3 + 1).SetCellValue(series[i].YValues[r]);
            }
        }
    }
}
