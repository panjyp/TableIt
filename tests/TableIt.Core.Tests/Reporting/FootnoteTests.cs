using NPOI.XWPF.UserModel;
using TableIt.Core.FileFormats;
using TableIt.Core.Tabulation;
using TableIt.Core.Tests.FileFormats;
using TableIt.Reporting;

namespace TableIt.Core.Tests.Reporting;

public class FootnoteTests
{
    [Fact]
    public void WriteFullReport_IncludesTheFootnoteWhenProvided()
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
        var outputPath = Path.Combine(Path.GetTempPath(), $"footnote_{Guid.NewGuid():N}.docx");
        try
        {
            BannerReportWriter.WriteFullReport(outputPath, banFile.Title, [q01], banFile.Banners, ctx, banFile.AColumn, "Base sizes under 30 should be interpreted with caution.");

            using var stream = File.OpenRead(outputPath);
            using var doc = new XWPFDocument(stream);
            var text = string.Join("\n", doc.BodyElements.OfType<XWPFParagraph>().Select(p => p.Text));

            Assert.Contains("Base sizes under 30 should be interpreted with caution.", text);
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    [Fact]
    public void WriteFullReport_OmitsFootnoteParagraphWhenNoneProvided()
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
        var outputPath = Path.Combine(Path.GetTempPath(), $"nofootnote_{Guid.NewGuid():N}.docx");
        try
        {
            BannerReportWriter.WriteFullReport(outputPath, banFile.Title, [q01], banFile.Banners, ctx, banFile.AColumn);

            using var stream = File.OpenRead(outputPath);
            using var doc = new XWPFDocument(stream);

            // Title, then straight into the question heading — no blank/footnote paragraph in between.
            var paragraphs = doc.BodyElements.OfType<XWPFParagraph>().Select(p => p.Text).ToList();
            Assert.Equal(banFile.Title, paragraphs[0]);
            Assert.Equal($"Q01: {q01.QText}", paragraphs[1]);
        }
        finally
        {
            File.Delete(outputPath);
        }
    }
}
