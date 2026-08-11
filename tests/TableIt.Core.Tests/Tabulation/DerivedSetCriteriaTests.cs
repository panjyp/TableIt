using TableIt.Core.FileFormats;
using TableIt.Core.Tabulation;

namespace TableIt.Core.Tests.Tabulation;

/// <summary>
/// Two real-world bugs found by mining every project under D:\TableIt! rather than just the one
/// curated 2021 sample: (1) EvaluateBannerMembership crashed on diff columns' empty BCriteria —
/// covered in DiffColumnAndDecimalTests — and (2) banner criteria referencing a multi-response
/// question only checked its first answer column. Both surfaced from
/// D:\TableIt!\TableItIssues\SignificanceIssue01\NewestTest.ban, the original developer's own
/// significance-testing test banner, whose "(Q32 = 1 ...) OR (Q32 = 8 ...)" / "(Q32 &lt;&gt; 1 ...)
/// AND (Q32 &lt;&gt; 8 ...)" pair references Q32, a 9-column multi-response question — the two
/// columns are logical complements (De Morgan's), so every respondent must fall into exactly one.
/// </summary>
public class DerivedSetCriteriaTests
{
    private const string Dir = @"D:\TableIt!\TableItIssues\SignificanceIssue01\";

    [Fact]
    public void CriteriaEvaluator_TwoSetAndOrOnAMultiResponseQuestion_PartitionsRespondentsExactly()
    {
        var questFile = QuestFile.Read(Dir + "1213905 Final.qst");
        var datFile = DelimitedDataFileReader.Read(Dir + "Final 1213905 data_Final.dat");
        var indexResult = DataIndexBuilder.Build(questFile.Questions, datFile.ColumnLabels, datFile.Delimiter);
        Assert.Empty(indexResult.Warnings);

        var banFile = BanFile.Read(Dir + "NewestTest.ban");
        var ctx = new TabulationContext
        {
            QuestionsByQid = questFile.Questions.ToDictionary(q => q.Qid),
            DataIndexByQid = indexResult.ByQid,
            RespondentData = new InMemoryRespondentMatrix(datFile.Values),
            Weights = Enumerable.Repeat(1.0, datFile.NumRespondents).ToArray(),
        };

        var q32 = questFile.Questions.Single(q => q.Qid == "Q32");
        Assert.Equal(2, q32.QType); // multi-response
        Assert.Equal(9, q32.MaxResp);

        var awareBanner = banFile.Banners.Single(b => b.BCriteria == "(Q32 = 1 Heard of STDTes) OR (Q32 = 8 Heard of Sexual)");
        var notAwareBanner = banFile.Banners.Single(b => b.BCriteria == "(Q32 <> 1 Heard of STDTes) AND (Q32 <> 8 Heard of Sexual)");

        var awareMask = CriteriaEvaluator.Evaluate(awareBanner.BCriteria, ctx);
        var notAwareMask = CriteriaEvaluator.Evaluate(notAwareBanner.BCriteria, ctx);

        for (var i = 0; i < datFile.NumRespondents; i++)
        {
            Assert.NotEqual(awareMask[i], notAwareMask[i]); // exactly one of the pair, never both, never neither.
        }

        // A respondent who selected option 8 in their 8th answer column only must be "Aware" and
        // not "Not Aware" -- this is the exact shape that exposed the first-column-only bug.
        var respondentIndex = Enumerable.Range(0, datFile.NumRespondents)
            .First(i => datFile.Values[i, indexResult.ByQid["Q32"].StartIndex + 7] == 8);
        Assert.True(awareMask[respondentIndex]);
        Assert.False(notAwareMask[respondentIndex]);
    }
}
