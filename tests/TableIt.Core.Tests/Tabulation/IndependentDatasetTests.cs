using TableIt.Core;
using TableIt.Core.FileFormats;
using TableIt.Core.Tabulation;

namespace TableIt.Core.Tests.Tabulation;

/// <summary>
/// Cross-validates the engine against a completely independent real project — the 2020 wave of
/// the same annual survey, at D:\TableIt!\TableIt!\ (828 respondents, vs. the 2021 wave's 404
/// used everywhere else in this test suite). Different year, different respondents, never
/// touched during development of the ported engine — this is the strongest evidence the port
/// generalizes rather than being fitted to one sample file.
/// </summary>
public class IndependentDatasetTests
{
    private const string Dir = @"D:\TableIt!\TableIt!\";

    [Fact]
    public void CountSingleResponse_MatchesReal2020BookFestivalReportOutput()
    {
        var questFile = QuestFile.Read(Dir + "2020 BookFestival.qst");
        var datFile = DelimitedDataFileReader.Read(Dir + "NBF_Final.dat");
        var indexResult = DataIndexBuilder.Build(questFile.Questions, datFile.ColumnLabels, datFile.Delimiter);
        Assert.Empty(indexResult.Warnings);

        var banFile = BanFile.Read(Dir + "Banner1 - Demographics.ban");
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

        // Read directly from TableIt!\Banner1 - Demographics rowstats.docx (rows 6, 8, 11, 15, 19).
        double[] expectedBase = [827, 9, 87, 279, 447, 375, 447, 94, 706, 644, 138, 476, 348, 34, 158, 619];
        int[] expectedVeryPositive = [65, 56, 54, 62, 70, 60, 70, 55, 67, 65, 69, 62, 70, 53, 62, 67];
        int[] expectedSomewhatPositive = [26, 44, 36, 28, 23, 30, 23, 36, 25, 27, 22, 27, 24, 35, 28, 25];
        int[] expectedNeutral = [4, 0, 5, 4, 4, 4, 4, 3, 4, 4, 4, 6, 2, 6, 6, 3];
        int[] expectedSomewhatNegative = [3, 0, 5, 3, 3, 3, 3, 3, 3, 2, 3, 3, 3, 0, 4, 3];

        var responses = result.Responses.ToList();
        int RowFor(string text) => responses.FindIndex(r => r.RespText == text) + 1 + TabulationConstants.Counters;
        var veryPositiveRow = RowFor("5. Very positive");
        var somewhatPositiveRow = RowFor("4. Somewhat positive");
        var neutralRow = RowFor("3. Neutral");
        var somewhatNegativeRow = RowFor("2. Somewhat negative");

        for (var col = 0; col < banFile.Banners.Count; col++)
        {
            Assert.Equal(expectedBase[col], result.CountArray[6, col]);

            int PctOf(int row) => (int)Math.Round(result.CountArray[row, col] / result.CountArray[6, col] * 100);
            Assert.Equal(expectedVeryPositive[col], PctOf(veryPositiveRow));
            Assert.Equal(expectedSomewhatPositive[col], PctOf(somewhatPositiveRow));
            Assert.Equal(expectedNeutral[col], PctOf(neutralRow));
            Assert.Equal(expectedSomewhatNegative[col], PctOf(somewhatNegativeRow));
        }
    }
}
