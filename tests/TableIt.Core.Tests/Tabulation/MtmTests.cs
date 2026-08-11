using TableIt.Core.Models;
using TableIt.Core.Tabulation;
using TableIt.Core.Tabulation.Mtm;

namespace TableIt.Core.Tests.Tabulation;

/// <summary>
/// No real MTM dial-test data exists anywhere in the sample data (confirmed by searching all of
/// D:\TableIt!), so unlike the rest of this port, this is validated with small hand-computable
/// synthetic data rather than against a known-good legacy report.
/// </summary>
public class MtmTests
{
    [Fact]
    public void MtmDataFileReader_ParsesLetterRatingsAndZeroAsNoValue()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mtm_{Guid.NewGuid():N}.txt");
        File.WriteAllLines(path, ["ABCDE0", "AA0BB0"]);
        try
        {
            var file = MtmDataFileReader.Read(path);

            Assert.Equal(2, file.NumRespondents);
            Assert.Equal(6, file.NumTimePoints);
            Assert.Equal(5, file.Values[0, 0]); // A
            Assert.Equal(4, file.Values[0, 1]); // B
            Assert.Equal(3, file.Values[0, 2]); // C
            Assert.Equal(2, file.Values[0, 3]); // D
            Assert.Equal(1, file.Values[0, 4]); // E
            Assert.True(double.IsNaN(file.Values[0, 5])); // 0 = no value
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void MtmPlotCalculator_ComputesWeightedMeanRatingPerTimePoint()
    {
        // 4 respondents, question "SEG" = 1 for the first two (line "Group A"), 2 for the rest.
        var ctx = new TabulationContext
        {
            QuestionsByQid = new Dictionary<string, Question>(),
            DataIndexByQid = new Dictionary<string, DataIndex> { ["SEG"] = new() { StartIndex = 0, NumIndex = 1 } },
            RespondentData = new InMemoryRespondentMatrix(new double[,]
            {
                { 1 }, { 1 }, { 2 }, { 2 },
            }),
            Weights = [1, 1, 1, 1],
        };

        // Time point 0: Group A ratings = 5,3 -> mean 4. Time point 1: ratings = 5,NaN -> mean 5 (only counted respondent).
        var mtmData = new MtmDataFile
        {
            Values = new double[,]
            {
                { 5, 5 },
                { 3, double.NaN },
                { 1, 1 },
                { 1, 1 },
            },
        };

        var split = new MtmSplit("Test Split", "SEG", [new MtmLine("Group A", [1]), new MtmLine("Group B", [2])]);
        var computed = MtmPlotCalculator.Compute(ctx, mtmData, split, tpStart: 0, tpStop: 1, sampleRateSeconds: 2);

        var groupA = computed.Single(l => l.Caption == "Group A");
        // Stepped series: 2 points per time point (start/end of its 2-second span).
        Assert.Equal([0, 2, 2, 4], groupA.XValues);
        Assert.Equal([4, 4, 5, 5], groupA.YValues);

        var groupB = computed.Single(l => l.Caption == "Group B");
        Assert.Equal([1, 1, 1, 1], groupB.YValues); // both respondents rate 1 at both time points.
    }
}
