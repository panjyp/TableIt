using NPOI.XWPF.UserModel;
using TableIt.Core.FileFormats;
using TableIt.Core.Tabulation;
using TableIt.Core.Tests.FileFormats;
using TableIt.Reporting;

namespace TableIt.Core.Tests.Reporting;

public class FullReportWriterTests
{
    /// <summary>
    /// Ground-truth check that WriteFullReport wires CalcPropDiffStat/CalcMeanDiffStat into the
    /// actual document correctly (not just that the underlying engine computes them right in
    /// isolation) — the same significance letters validated in TabulationEngineTests should
    /// show up in the generated table's letter rows, for Q01 against Banner1-Demographics.
    /// </summary>
    [Fact]
    public void WriteFullReport_IncludesSignificanceLetterRows()
    {
        var questFile = QuestFile.Read(SampleFiles.Qst);
        var datFile = DelimitedDataFileReader.Read(SampleFiles.Dat);
        var indexResult = DataIndexBuilder.Build(questFile.Questions, datFile.ColumnLabels, datFile.Delimiter);
        var banFile = BanFile.Read(SampleFiles.Ban);

        var ctx = new TabulationContext
        {
            QuestionsByQid = questFile.Questions.ToDictionary(q => q.Qid),
            DataIndexByQid = indexResult.ByQid,
            RespondentData = new InMemoryRespondentMatrix(datFile.Values),
            Weights = Enumerable.Repeat(1.0, datFile.NumRespondents).ToArray(),
        };

        var q01 = questFile.Questions.Single(q => q.Qid == "Q01");
        var outputPath = Path.Combine(Path.GetTempPath(), $"fullreport_{Guid.NewGuid():N}.docx");
        try
        {
            BannerReportWriter.WriteFullReport(outputPath, banFile.Title, [q01], banFile.Banners, ctx, banFile.AColumn);

            using var stream = File.OpenRead(outputPath);
            using var doc = new XWPFDocument(stream);
            var table = doc.Tables.Single();

            // Header is 8 rows now (group letters, CtLabel, rule, ClLabel, "(%)", rule, Base,
            // blank spacer) — matched against the real "Banner 1.docx" report's table structure —
            // so the first data row is row 8, not row 3.
            // Row 8 = "5. Very positive" percentages, row 9 = its significance letters.
            // Column index N (1-based) is banner N: banner3="C", banner4="B", banner10="J", banner11="I", banner12="L", banner13="K".
            Assert.Equal("5. Very positive", table.GetRow(8).GetCell(0).GetText());
            AssertRow(table.GetRow(9), ["", "", "", "C", "B", "", "", "", "", "", "J", "I", "L", "K", "", "", ""]);

            // Mean row + its own significance-letter row (from CalcMeanDiffStat, a different test than the rows above):
            // banner8="H", banner9="G", banner12="L", banner13="K".
            var meanRowIndex = Enumerable.Range(0, table.Rows.Count).First(r => table.GetRow(r).GetCell(0).GetText() == "Mean");
            AssertRow(table.GetRow(meanRowIndex + 1), ["", "", "", "", "", "", "", "", "H", "G", "", "", "L", "K", "", "", ""]);
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    private static void AssertRow(XWPFTableRow row, string[] expectedCells)
    {
        for (var c = 0; c < expectedCells.Length; c++)
        {
            Assert.Equal(expectedCells[c], row.GetCell(c).GetText());
        }
    }
}
