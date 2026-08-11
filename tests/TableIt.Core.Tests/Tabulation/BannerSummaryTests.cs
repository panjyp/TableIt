using TableIt.Core.FileFormats;
using TableIt.Core.Tabulation;
using TableIt.Core.Tests.FileFormats;

namespace TableIt.Core.Tests.Tabulation;

/// <summary>
/// No sample docx in TableIt!\ has "Banner Summary" turned on, so there's no legacy output to
/// match digit-for-digit — these instead check the mathematical properties addbansum's
/// cross-tab must have, against the real Banner1-Demographics.ban: the diagonal (a column
/// AND'd with itself) must equal that column's own base, off-diagonal cells must be symmetric
/// (AND is commutative), and the row/column bases must match the already-validated
/// TabulationEngine base counts exactly (same "ALL"/criteria membership, just computed via a
/// different code path).
/// </summary>
public class BannerSummaryTests
{
    [Fact]
    public void ComputeCounts_DiagonalEqualsEachColumnsOwnBase()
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

        var membership = TabulationEngine.EvaluateBannerMembership(ctx, banFile.Banners);
        var counts = BannerSummaryCalculator.ComputeCounts(banFile.Banners, membership, ctx.Weights);

        // Base row known from earlier ground-truth tests: the Total column's base is every respondent.
        Assert.Equal(datFile.NumRespondents, counts[0, 0]);

        for (var col = 0; col < banFile.Banners.Count; col++)
        {
            Assert.Equal(counts[0, col], counts[col + 1, col]); // X AND X == X
        }
    }

    [Fact]
    public void ComputeCounts_OffDiagonalCellsAreSymmetric()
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

        var membership = TabulationEngine.EvaluateBannerMembership(ctx, banFile.Banners);
        var counts = BannerSummaryCalculator.ComputeCounts(banFile.Banners, membership, ctx.Weights);

        for (var row = 0; row < banFile.Banners.Count; row++)
        {
            for (var col = 0; col < banFile.Banners.Count; col++)
            {
                Assert.Equal(counts[row + 1, col], counts[col + 1, row]);
            }
        }

        // Spot check against the already-validated Age1/18-24 base (4) -- that column's row can
        // never exceed its own base when intersected with anything else.
        var age1_18to24 = banFile.Banners.ToList().FindIndex(b => b.ClLabel == "18-24");
        Assert.Equal(4, counts[0, age1_18to24]);
        for (var col = 0; col < banFile.Banners.Count; col++)
        {
            Assert.True(counts[age1_18to24 + 1, col] <= 4);
        }
    }

    [Fact]
    public void BuildDisplayRows_InsertsGroupHeadersForMultiColumnTopLabels()
    {
        var banFile = BanFile.Read(SampleFiles.Ban);
        var rows = BannerSummaryCalculator.BuildDisplayRows(banFile.Banners);

        // Total is a lone column (no header); Age1 has 4 sub-columns (gets a header).
        Assert.Contains(rows, r => r is { IsGroupHeader: false, Label: "Total" });
        Assert.Contains(rows, r => r is { IsGroupHeader: true, Label: "Age1" });
        Assert.DoesNotContain(rows, r => r is { IsGroupHeader: false, Label: "Age1" });
    }
}
