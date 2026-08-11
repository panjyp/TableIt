using TableIt.Core;
using TableIt.Core.FileFormats;
using TableIt.Core.Models;
using TableIt.Core.Tabulation;
using TableIt.Core.Tests.FileFormats;

namespace TableIt.Core.Tests.Tabulation;

public class TabulationEngineTests
{
    private static TabulationContext BuildContext(QuestionFile questFile, DelimitedDataFile datFile, DataIndexResult indexResult)
    {
        return new TabulationContext
        {
            QuestionsByQid = questFile.Questions.ToDictionary(q => q.Qid),
            DataIndexByQid = indexResult.ByQid,
            RespondentData = new InMemoryRespondentMatrix(datFile.Values),
            Weights = Enumerable.Repeat(1.0, datFile.NumRespondents).ToArray(),
        };
    }

    [Fact]
    public void CountSingleResponse_TotalColumnBaseMatchesRespondentCount()
    {
        var questFile = QuestFile.Read(SampleFiles.Qst);
        var datFile = DelimitedDataFileReader.Read(SampleFiles.Dat);
        var indexResult = DataIndexBuilder.Build(questFile.Questions, datFile.ColumnLabels, datFile.Delimiter);
        var banFile = BanFile.Read(SampleFiles.Ban);
        var ctx = BuildContext(questFile, datFile, indexResult);

        var q01 = questFile.Questions.Single(q => q.Qid == "Q01");
        var baseFilter = TabulationEngine.EvaluateBaseFilter(ctx, q01);
        var bannerMembership = TabulationEngine.EvaluateBannerMembership(ctx, banFile.Banners);

        var result = TabulationEngine.CountSingleResponse(ctx, q01, banFile.Banners, bannerMembership, baseFilter);

        // Column 0 is "Total" / criteria "ALL" — its weighted base should equal every respondent (unweighted, unfiltered).
        Assert.Equal(datFile.NumRespondents, result.CountArray[0, 0]);

        // Every response-code row for the Total column should sum (plus DK/Refused/Blank/Invalid) to the base.
        double sum = 0;
        for (var row = 1; row <= 5; row++)
        {
            sum += result.CountArray[row, 0];
        }
        sum += result.CountArray[6, 0];
        Assert.Equal(result.CountArray[0, 0], sum, precision: 6);

        // The demographic sub-columns (Age/Gender/Race/etc.) are non-overlapping partitions,
        // so their bases must each be <= the Total column's base.
        for (var col = 1; col < banFile.Banners.Count; col++)
        {
            Assert.True(result.CountArray[0, col] <= result.CountArray[0, 0]);
        }
    }

    [Fact]
    public void CountSingleResponse_MeanIsWithinTheQuestionsResponseRange()
    {
        var questFile = QuestFile.Read(SampleFiles.Qst);
        var datFile = DelimitedDataFileReader.Read(SampleFiles.Dat);
        var indexResult = DataIndexBuilder.Build(questFile.Questions, datFile.ColumnLabels, datFile.Delimiter);
        var banFile = BanFile.Read(SampleFiles.Ban);
        var ctx = BuildContext(questFile, datFile, indexResult);

        var q01 = questFile.Questions.Single(q => q.Qid == "Q01");
        var responses = ResponseListParser.Parse(q01.RespList);
        var baseFilter = TabulationEngine.EvaluateBaseFilter(ctx, q01);
        var bannerMembership = TabulationEngine.EvaluateBannerMembership(ctx, banFile.Banners);

        var result = TabulationEngine.CountSingleResponse(ctx, q01, banFile.Banners, bannerMembership, baseFilter);

        var minCode = responses.Min(r => r.RespVal);
        var maxCode = responses.Max(r => r.RespVal);
        var mean = result.StatArray[1, 0];

        Assert.InRange(mean, minCode, maxCode);
    }

    /// <summary>
    /// Ground-truth regression test: the exact numbers below were read directly out of the real
    /// legacy-generated report (TableIt!\Banner1 - Demographics.docx) — "Base (Question)" = 402
    /// and the "5. Very positive" percentage row across all 16 banner columns. This is the
    /// verification that the ported countsrvals/CalcStat produce byte-for-byte the same output
    /// as the VB6 app for real survey data, not just internally-consistent numbers.
    /// </summary>
    [Fact]
    public void CountSingleResponse_MatchesRealLegacyReportOutput()
    {
        var questFile = QuestFile.Read(SampleFiles.Qst);
        var datFile = DelimitedDataFileReader.Read(SampleFiles.Dat);
        var indexResult = DataIndexBuilder.Build(questFile.Questions, datFile.ColumnLabels, datFile.Delimiter);
        var banFile = BanFile.Read(SampleFiles.Ban);
        var ctx = BuildContext(questFile, datFile, indexResult);

        var q01 = questFile.Questions.Single(q => q.Qid == "Q01");
        var baseFilter = TabulationEngine.EvaluateBaseFilter(ctx, q01);
        var bannerMembership = TabulationEngine.EvaluateBannerMembership(ctx, banFile.Banners);
        var result = TabulationEngine.CountSingleResponse(ctx, q01, banFile.Banners, bannerMembership, baseFilter);

        // "Base (Question)" in the report is the valid-response total (countarray row 6), not the raw N.
        Assert.Equal(402, result.CountArray[6, 0]);

        var veryPositiveRow = Array.FindIndex(result.Responses.ToArray(), r => r.RespText == "5. Very positive") + 1 + 6;
        int[] expectedPercentages = [72, 75, 50, 78, 73, 72, 73, 65, 74, 71, 82, 62, 81, 85, 79, 70];

        for (var col = 0; col < banFile.Banners.Count; col++)
        {
            var validTotal = result.CountArray[6, col];
            var actualPercentage = (int)Math.Round(result.CountArray[veryPositiveRow, col] / validTotal * 100);
            Assert.Equal(expectedPercentages[col], actualPercentage);
        }
    }

    /// <summary>
    /// Ground-truth regression test for countmrvals + base-filter criteria: Q05B is
    /// multi-response with a filtered base (basecriteria "12,Q05A,12" — anyone who marked
    /// code 12 in any of Q05A's answer columns). "Base (Filter: ...)" = 17 and the "Local
    /// event organized by a state or local public library" row, both read directly from
    /// TableIt!\Q05BCD counts.docx.
    /// </summary>
    [Fact]
    public void CountMultiResponse_MatchesRealLegacyReportOutput()
    {
        var questFile = QuestFile.Read(SampleFiles.Qst);
        var datFile = DelimitedDataFileReader.Read(SampleFiles.Dat);
        var indexResult = DataIndexBuilder.Build(questFile.Questions, datFile.ColumnLabels, datFile.Delimiter);
        var banFile = BanFile.Read(SampleFiles.Ban);
        var ctx = BuildContext(questFile, datFile, indexResult);

        var q05b = questFile.Questions.Single(q => q.Qid == "Q05B");
        var baseFilter = TabulationEngine.EvaluateBaseFilter(ctx, q05b);
        var bannerMembership = TabulationEngine.EvaluateBannerMembership(ctx, banFile.Banners);
        var result = TabulationEngine.CountMultiResponse(ctx, q05b, banFile.Banners, bannerMembership, baseFilter);

        int[] expectedBase = [17, 1, 1, 6, 9, 8, 9, 2, 14, 15, 2, 4, 13, 5, 3, 9];
        int[] expectedLibraryCount = [11, 0, 0, 3, 8, 3, 8, 1, 10, 9, 2, 3, 8, 1, 3, 7];

        var libraryRow = Array.FindIndex(
            result.Responses.ToArray(),
            r => r.RespText == "Local event organized by a state or local public library") + 1 + 6;

        for (var col = 0; col < banFile.Banners.Count; col++)
        {
            Assert.Equal(expectedBase[col], result.CountArray[6, col]);
            Assert.Equal(expectedLibraryCount[col], result.CountArray[libraryRow, col]);
        }
    }

    /// <summary>
    /// Ground-truth regression test for net tabulation: Q02 has 13 nets grouping its ~250
    /// verbatim-coded responses. "Base (Filter: (Q01 equals 5. Very positive or 4. Somewhat
    /// positive))" = 268 and the "Authors (Net)" percentage row, both read directly from
    /// TableIt!\Banner1 - Demographics.docx.
    /// </summary>
    [Fact]
    public void CountMultiResponse_NetsMatchRealLegacyReportOutput()
    {
        var questFile = QuestFile.Read(SampleFiles.Qst);
        var datFile = DelimitedDataFileReader.Read(SampleFiles.Dat);
        var indexResult = DataIndexBuilder.Build(questFile.Questions, datFile.ColumnLabels, datFile.Delimiter);
        var banFile = BanFile.Read(SampleFiles.Ban);
        var ctx = BuildContext(questFile, datFile, indexResult);

        var q02 = questFile.Questions.Single(q => q.Qid == "Q02");
        var baseFilter = TabulationEngine.EvaluateBaseFilter(ctx, q02);
        var bannerMembership = TabulationEngine.EvaluateBannerMembership(ctx, banFile.Banners);
        var result = TabulationEngine.CountMultiResponse(ctx, q02, banFile.Banners, bannerMembership, baseFilter);

        int[] expectedBase = [268, 4, 22, 98, 144, 124, 144, 28, 232, 207, 43, 115, 153, 17, 54, 197];
        int[] expectedAuthorsPercent = [54, 75, 36, 48, 60, 47, 60, 57, 53, 57, 47, 57, 51, 53, 46, 56];

        Assert.Equal(13, result.Nets.Count);
        // NetText carries a raw embedded tab character before the label (the source netlist
        // data has "...;\tAuthors (Net)" — nettext is copied verbatim past the member-list
        // terminator with no whitespace stripping, matching module1.Bas's parsenets exactly).
        var authorsNetIndex = result.Nets.ToList().FindIndex(n => n.NetText.Trim() == "Authors (Net)");
        Assert.True(authorsNetIndex >= 0, "Expected to find the 'Authors (Net)' net.");
        var authorsRow = result.Responses.Count + 6 + authorsNetIndex + 1;

        for (var col = 0; col < banFile.Banners.Count; col++)
        {
            Assert.Equal(expectedBase[col], result.CountArray[6, col]);
            var actualPercent = (int)Math.Round(result.CountArray[authorsRow, col] / result.CountArray[6, col] * 100);
            Assert.Equal(expectedAuthorsPercent[col], actualPercent);
        }
    }

    /// <summary>
    /// Ground-truth regression test for CalcMeanDiffStat: read directly from the "Mean" row and
    /// its significance-letter row (row 31, via NPOI table cell inspection since the letters
    /// live in their own row/cells) in TableIt!\Banner1 - Demographics.docx. Only the Gender
    /// (Male/Female) and "Reside in:" (DMV/Other) groups are mean-significant for Q01 — Age1,
    /// Age2, Race, and Education are not, which is exactly as informative a check as the
    /// positive cases (it proves the ANOVA gate isn't just flagging everything).
    /// </summary>
    [Fact]
    public void CalcMeanDiffStat_MatchesRealLegacyReportOutput()
    {
        var questFile = QuestFile.Read(SampleFiles.Qst);
        var datFile = DelimitedDataFileReader.Read(SampleFiles.Dat);
        var indexResult = DataIndexBuilder.Build(questFile.Questions, datFile.ColumnLabels, datFile.Delimiter);
        var banFile = BanFile.Read(SampleFiles.Ban);
        var ctx = BuildContext(questFile, datFile, indexResult);

        var q01 = questFile.Questions.Single(q => q.Qid == "Q01");
        var baseFilter = TabulationEngine.EvaluateBaseFilter(ctx, q01);
        var bannerMembership = TabulationEngine.EvaluateBannerMembership(ctx, banFile.Banners);
        var result = TabulationEngine.CountSingleResponse(ctx, q01, banFile.Banners, bannerMembership, baseFilter);

        var groups = BannerGroupBuilder.Build(banFile.Banners, banFile.AColumn);
        Assert.Equal(
            [(2, 5), (6, 7), (8, 9), (10, 11), (12, 13), (14, 16)],
            groups.Select(g => (g.StartColumn, g.EndColumn)));

        SignificanceTesting.CalcMeanDiffStat(q01, result.Responses, banFile.Banners, groups, result.CountArray, result.StatArray, banFile.AColumn);

        var expectedLabels = new Dictionary<int, string> { [8] = "H", [9] = "G", [12] = "L", [13] = "K" };
        for (var i = 1; i <= banFile.Banners.Count; i++)
        {
            Assert.Equal(expectedLabels.GetValueOrDefault(i, ""), banFile.Banners[i - 1].StatLabel);
        }

        double[] expectedMeans = [4.55, 4.75, 4.25, 4.65, 4.55, 4.57, 4.55, 4.31, 4.60, 4.53, 4.70, 4.36, 4.71, 4.81, 4.64, 4.52];
        for (var col = 0; col < banFile.Banners.Count; col++)
        {
            Assert.Equal(expectedMeans[col], result.StatArray[1, col], precision: 2);
        }
    }

    /// <summary>
    /// Ground-truth regression test for CalcPropDiffStat (Marascuilo procedure + 2-column
    /// proportion z-test fallback): read directly from the significance-letter row beneath
    /// "5. Very positive" (table row 9) in TableIt!\Banner1 - Demographics.docx, via NPOI cell
    /// inspection. Age1 (4 columns, >=3 non-zero bases) exercises the Marascuilo branch; Race
    /// and "Reside in:" (2 columns each) exercise the 2-column z-test branch — Gender, Age2,
    /// and Education are not significant for this response and correctly get no label.
    /// </summary>
    [Fact]
    public void CalcPropDiffStat_MatchesRealLegacyReportOutput()
    {
        var questFile = QuestFile.Read(SampleFiles.Qst);
        var datFile = DelimitedDataFileReader.Read(SampleFiles.Dat);
        var indexResult = DataIndexBuilder.Build(questFile.Questions, datFile.ColumnLabels, datFile.Delimiter);
        var banFile = BanFile.Read(SampleFiles.Ban);
        var ctx = BuildContext(questFile, datFile, indexResult);

        var q01 = questFile.Questions.Single(q => q.Qid == "Q01");
        var baseFilter = TabulationEngine.EvaluateBaseFilter(ctx, q01);
        var bannerMembership = TabulationEngine.EvaluateBannerMembership(ctx, banFile.Banners);
        var result = TabulationEngine.CountSingleResponse(ctx, q01, banFile.Banners, bannerMembership, baseFilter);

        var groups = BannerGroupBuilder.Build(banFile.Banners, banFile.AColumn);
        var basearray = BaseArrayBuilder.Build(q01, banFile.Banners, result.CountArray, result.Responses.Count);

        Assert.Equal("5. Very positive", result.Responses[0].RespText);
        var veryPositiveRow = 1 + TabulationConstants.Counters;

        SignificanceTesting.CalcPropDiffStat(q01, banFile.Banners, groups, result.CountArray, basearray, veryPositiveRow, banFile.AColumn);

        var expectedLabels = new Dictionary<int, string> { [3] = "C", [4] = "B", [10] = "J", [11] = "I", [12] = "L", [13] = "K" };
        for (var i = 1; i <= banFile.Banners.Count; i++)
        {
            Assert.Equal(expectedLabels.GetValueOrDefault(i, ""), banFile.Banners[i - 1].StatLabel);
        }
    }

    /// <summary>
    /// Ground-truth regression test for TopBottomBoxCalculator: read directly from the
    /// "Top 2 box"/"Bottom 3 box" rows (table rows 23 and 26, via NPOI cell inspection) in
    /// TableIt!\Banner1 - Demographics.docx. Confirms these sum the already-rounded per-response
    /// percentages rather than rounding a summed raw count — the two aren't always the same number.
    /// </summary>
    [Fact]
    public void TopBottomBoxCalculator_MatchesRealLegacyReportOutput()
    {
        var questFile = QuestFile.Read(SampleFiles.Qst);
        var datFile = DelimitedDataFileReader.Read(SampleFiles.Dat);
        var indexResult = DataIndexBuilder.Build(questFile.Questions, datFile.ColumnLabels, datFile.Delimiter);
        var banFile = BanFile.Read(SampleFiles.Ban);
        var ctx = BuildContext(questFile, datFile, indexResult);

        var q01 = questFile.Questions.Single(q => q.Qid == "Q01");
        Assert.Equal(2, q01.TopBox);
        Assert.Equal(3, q01.BottomBox);

        var baseFilter = TabulationEngine.EvaluateBaseFilter(ctx, q01);
        var bannerMembership = TabulationEngine.EvaluateBannerMembership(ctx, banFile.Banners);
        var result = TabulationEngine.CountSingleResponse(ctx, q01, banFile.Banners, bannerMembership, baseFilter);
        var ordered = ResponseDisplayOrder.Order(result.Responses, result.CountArray, q01.DisplayOrder);

        double[] expectedTop2Box = [89, 100, 83, 92, 89, 90, 89, 85, 90, 89, 96, 83, 95, 96, 93, 88];
        double[] expectedBottom3Box = [10, 0, 17, 9, 10, 10, 10, 16, 9, 11, 4, 17, 5, 4, 6, 11];

        for (var col = 0; col < banFile.Banners.Count; col++)
        {
            Assert.Equal(expectedTop2Box[col], TopBottomBoxCalculator.SumTopBoxPercent(ordered, result.CountArray, col, q01.TopBox));
            Assert.Equal(expectedBottom3Box[col], TopBottomBoxCalculator.SumBottomBoxPercent(ordered, result.CountArray, col, q01.BottomBox));
        }
    }

    [Fact]
    public void CriteriaEvaluator_RejectsAllSpecialCase()
    {
        var questFile = QuestFile.Read(SampleFiles.Qst);
        var datFile = DelimitedDataFileReader.Read(SampleFiles.Dat);
        var indexResult = DataIndexBuilder.Build(questFile.Questions, datFile.ColumnLabels, datFile.Delimiter);
        var ctx = BuildContext(questFile, datFile, indexResult);

        var mask = CriteriaEvaluator.Evaluate("ALL", ctx);

        Assert.All(mask, Assert.True);
        Assert.Equal(datFile.NumRespondents, mask.Length);
    }
}
