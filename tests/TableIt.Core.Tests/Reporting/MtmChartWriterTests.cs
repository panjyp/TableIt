using NPOI.XSSF.UserModel;
using TableIt.Reporting.Mtm;

namespace TableIt.Core.Tests.Reporting;

public class MtmChartWriterTests
{
    [Fact]
    public void Write_ProducesAReopenableWorkbookWithDataAndAChart()
    {
        MtmSeries[] series =
        [
            new("Brand A", [0, 1, 2, 3, 4], [50, 55, 60, 58, 62]),
            new("Brand B", [0, 1, 2, 3, 4], [45, 47, 44, 50, 52]),
        ];

        var outputPath = Path.Combine(Path.GetTempPath(), $"mtm_{Guid.NewGuid():N}.xlsx");
        try
        {
            MtmChartWriter.Write(outputPath, "Ad Test", "Time (seconds)", "% Positive", series);

            Assert.True(File.Exists(outputPath));

            using var stream = File.OpenRead(outputPath);
            using var workbook = new XSSFWorkbook(stream);
            var dataSheet = workbook.GetSheet("Data");
            Assert.Equal("Brand A (time)", dataSheet.GetRow(0).GetCell(0).StringCellValue);
            Assert.Equal(60d, dataSheet.GetRow(3).GetCell(1).NumericCellValue);

            var chartSheet = (XSSFSheet)workbook.GetSheet("Chart");
            var drawing = (XSSFDrawing)chartSheet.CreateDrawingPatriarch();
            Assert.NotEmpty(drawing.GetCharts());
        }
        finally
        {
            File.Delete(outputPath);
        }
    }
}
