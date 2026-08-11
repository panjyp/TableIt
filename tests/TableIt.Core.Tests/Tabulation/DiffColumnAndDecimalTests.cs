using TableIt.Core.FileFormats;
using TableIt.Core.Tabulation;

namespace TableIt.Core.Tests.Tabulation;

/// <summary>
/// Uses "testdecimals" — a small project the original developer built at
/// D:\TableIt!\TableItIssues\SignificanceIssue01\ specifically to chase a decimal-precision bug
/// (module1.Bas's parseresps has a rounding fixup for "0.4334 != 0.4334", which this port
/// doesn't replicate — see ResponseListParser's doc comment) and to exercise a real diff column
/// (banner.IsDiff). Both were previously untested: no sample in TableIt!\ exercises either one.
/// </summary>
public class DiffColumnAndDecimalTests
{
    private const string Dir = @"D:\TableIt!\TableItIssues\SignificanceIssue01\";

    [Fact]
    public void CountSingleResponse_HandlesDecimalResponseCodesWithNoPrecisionLoss()
    {
        var questFile = QuestFile.Read(Dir + "testdecimals.qst");
        var datFile = DelimitedDataFileReader.Read(Dir + "testdecimals.dat");
        var indexResult = DataIndexBuilder.Build(questFile.Questions, datFile.ColumnLabels, datFile.Delimiter);
        Assert.Empty(indexResult.Warnings);

        var banFile = BanFile.Read(Dir + "testdecimals.ban");
        var ctx = new TabulationContext
        {
            QuestionsByQid = questFile.Questions.ToDictionary(q => q.Qid),
            DataIndexByQid = indexResult.ByQid,
            RespondentData = new InMemoryRespondentMatrix(datFile.Values),
            Weights = Enumerable.Repeat(1.0, datFile.NumRespondents).ToArray(),
        };

        var q02 = questFile.Questions.Single(q => q.Qid == "Q02");
        var baseFilter = TabulationEngine.EvaluateBaseFilter(ctx, q02);
        var bannerMembership = TabulationEngine.EvaluateBannerMembership(ctx, banFile.Banners);
        var result = TabulationEngine.CountSingleResponse(ctx, q02, banFile.Banners, bannerMembership, baseFilter);

        // 159 respondents, each with a distinct-ish decimal Q02 value (e.g. 25.09, 0.01, 99.48).
        // Every one must match a defined response code exactly -- unlike the legacy VB6 app,
        // which stores response codes as a 32-bit Single and compares against a 64-bit darray
        // value, this port parses both sides from text with the same double.Parse, so there's no
        // cross-precision mismatch to guard against in the first place.
        Assert.Equal(159, datFile.NumRespondents);
        Assert.Equal(159, result.CountArray[0, 0]);
        Assert.Equal(159, result.CountArray[6, 0]);
        Assert.Equal(0, result.CountArray[5, 0]); // Invalid bucket: would be nonzero if any value failed to match.
    }

    [Fact]
    public void CountSingleResponse_DiffColumnMatchesItsDiff1Diff2Columns()
    {
        var questFile = QuestFile.Read(Dir + "testdecimals.qst");
        var datFile = DelimitedDataFileReader.Read(Dir + "testdecimals.dat");
        var indexResult = DataIndexBuilder.Build(questFile.Questions, datFile.ColumnLabels, datFile.Delimiter);
        var banFile = BanFile.Read(Dir + "testdecimals.ban");

        var ctx = new TabulationContext
        {
            QuestionsByQid = questFile.Questions.ToDictionary(q => q.Qid),
            DataIndexByQid = indexResult.ByQid,
            RespondentData = new InMemoryRespondentMatrix(datFile.Values),
            Weights = Enumerable.Repeat(1.0, datFile.NumRespondents).ToArray(),
        };

        var diffBanner = banFile.Banners.Single(b => b.IsDiff);
        Assert.Equal("", diffBanner.BCriteria); // Real .ban files leave diff columns' criteria empty.
        Assert.Equal(3, diffBanner.Diff1);
        Assert.Equal(2, diffBanner.Diff2);

        var q02 = questFile.Questions.Single(q => q.Qid == "Q02");
        var baseFilter = TabulationEngine.EvaluateBaseFilter(ctx, q02);

        // EvaluateBannerMembership must not throw on the diff column's empty criteria.
        var bannerMembership = TabulationEngine.EvaluateBannerMembership(ctx, banFile.Banners);
        var result = TabulationEngine.CountSingleResponse(ctx, q02, banFile.Banners, bannerMembership, baseFilter);

        var diffColIndex = banFile.Banners.ToList().IndexOf(diffBanner);
        var col1Index = diffBanner.Diff1 - 1;
        var col2Index = diffBanner.Diff2 - 1;

        for (var row = 7; row <= 6 + result.Responses.Count; row++)
        {
            var expected = result.CountArray[row, col1Index] - result.CountArray[row, col2Index];
            Assert.Equal(expected, result.CountArray[row, diffColIndex]);
        }
    }
}
