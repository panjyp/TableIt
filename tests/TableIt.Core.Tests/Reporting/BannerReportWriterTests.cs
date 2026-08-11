using NPOI.XWPF.UserModel;
using TableIt.Core.FileFormats;
using TableIt.Core.Tabulation;
using TableIt.Core.Tests.FileFormats;
using TableIt.Reporting;

namespace TableIt.Core.Tests.Reporting;

public class BannerReportWriterTests
{
    [Fact]
    public void Write_ProducesADocxMatchingTheTabulatedNumbers()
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
        var baseFilter = TabulationEngine.EvaluateBaseFilter(ctx, q01);
        var bannerMembership = TabulationEngine.EvaluateBannerMembership(ctx, banFile.Banners);
        var result = TabulationEngine.CountSingleResponse(ctx, q01, banFile.Banners, bannerMembership, baseFilter);

        var outputPath = Path.Combine(Path.GetTempPath(), $"report_{Guid.NewGuid():N}.docx");
        try
        {
            BannerReportWriter.Write(outputPath, banFile.Title, q01, banFile.Banners, result);

            Assert.True(File.Exists(outputPath));
            Assert.True(new FileInfo(outputPath).Length > 0);

            using var stream = File.OpenRead(outputPath);
            using var reopened = new XWPFDocument(stream);
            var text = string.Join("\n", reopened.BodyElements
                .OfType<XWPFParagraph>()
                .Select(p => p.Text));

            Assert.Contains("Q01", text);
            Assert.Contains(banFile.Title, text);

            var table = reopened.Tables.Single();
            // Header is 8 rows now (group letters, CtLabel, rule, ClLabel, "(%)", rule, Base,
            // blank spacer) — matched against the real "Banner 1.docx" report's table structure.
            Assert.Equal("402", table.GetRow(6).GetCell(1).GetText());
            Assert.Equal("72%", table.GetRow(8).GetCell(1).GetText());

            var sectPr = reopened.Document.body.sectPr;
            var pageSize = sectPr.pgSz;
            Assert.Equal(NPOI.OpenXmlFormats.Wordprocessing.ST_PageOrientation.landscape, pageSize.orient);
            Assert.True(pageSize.w > pageSize.h);

            // Regression coverage: a table with no explicit column widths lets Word auto-fit
            // columns to content and run the table past the page's right margin instead of
            // shrinking to fit, which is what happened before SetFixedColumnWidths existed.
            var usableWidth = (long)pageSize.w - (long)sectPr.pgMar.left - (long)sectPr.pgMar.right;
            var ctTbl = table.GetCTTbl();
            var declaredGridWidth = ctTbl.tblGrid.gridCol.Sum(c => (long)c.w);
            Assert.True(declaredGridWidth <= usableWidth,
                $"Table grid width {declaredGridWidth} exceeds usable page width {usableWidth}.");

            // The reference report ("Banner 1.docx") has no tblBorders at all — NPOI's
            // CreateTable adds a full single-line grid by default, which rendered as unwanted
            // gridlines over every cell.
            Assert.Null(ctTbl.tblPr.tblBorders);

            // ...and no styles.xml is emitted, so paragraphs must carry explicit zero-spacing /
            // single line spacing or Word falls back to its own 8pt-after, 1.08-line defaults.
            var cellParagraph = table.GetRow(6).GetCell(0).Paragraphs[0].GetCTP();
            Assert.Equal(0u, cellParagraph.pPr.spacing.after);
            Assert.Equal(0u, cellParagraph.pPr.spacing.before);
            Assert.Equal("240", cellParagraph.pPr.spacing.line);
        }
        finally
        {
            File.Delete(outputPath);
        }
    }
}
