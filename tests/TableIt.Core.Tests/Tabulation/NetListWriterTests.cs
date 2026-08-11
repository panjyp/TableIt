using TableIt.Core.FileFormats;
using TableIt.Core.Tabulation;
using TableIt.Core.Tests.FileFormats;

namespace TableIt.Core.Tests.Tabulation;

/// <summary>
/// Round-trip check for the new WinForms net editor's serialization: parse Q02's real nets,
/// write them back out with NetListWriter, re-parse, and confirm tabulating against the
/// rewritten net list reproduces the exact same ground truth as the original
/// (CountMultiResponse_NetsMatchRealLegacyReportOutput) — proving the writer's format really is
/// the exact inverse of the parser, not just superficially similar.
/// </summary>
public class NetListWriterTests
{
    [Fact]
    public void Write_ThenParse_RoundTripsQ02NetsExactly()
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

        var q02 = questFile.Questions.Single(q => q.Qid == "Q02");
        var originalResponses = ResponseListParser.Parse(q02.RespList);
        var originalNets = NetListParser.Parse(q02.NetList, q02.NumNets, originalResponses);

        var rewrittenNetList = NetListWriter.Write(originalNets);
        q02.NetList = rewrittenNetList; // same NumNets — only the member/label encoding changes shape.

        var baseFilter = TabulationEngine.EvaluateBaseFilter(ctx, q02);
        var bannerMembership = TabulationEngine.EvaluateBannerMembership(ctx, banFile.Banners);
        var result = TabulationEngine.CountMultiResponse(ctx, q02, banFile.Banners, bannerMembership, baseFilter);

        int[] expectedBase = [268, 4, 22, 98, 144, 124, 144, 28, 232, 207, 43, 115, 153, 17, 54, 197];
        int[] expectedAuthorsPercent = [54, 75, 36, 48, 60, 47, 60, 57, 53, 57, 47, 57, 51, 53, 46, 56];

        var authorsNetIndex = result.Nets.ToList().FindIndex(n => n.NetText.Trim() == "Authors (Net)");
        Assert.True(authorsNetIndex >= 0);
        var authorsRow = result.Responses.Count + 6 + authorsNetIndex + 1;

        for (var col = 0; col < banFile.Banners.Count; col++)
        {
            Assert.Equal(expectedBase[col], result.CountArray[6, col]);
            var actualPercent = (int)Math.Round(result.CountArray[authorsRow, col] / result.CountArray[6, col] * 100);
            Assert.Equal(expectedAuthorsPercent[col], actualPercent);
        }
    }
}
