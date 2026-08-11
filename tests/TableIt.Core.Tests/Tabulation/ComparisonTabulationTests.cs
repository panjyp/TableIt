using TableIt.Core.FileFormats;
using TableIt.Core.Tabulation;
using TableIt.Core.Tests.FileFormats;

namespace TableIt.Core.Tests.Tabulation;

/// <summary>
/// There's no second real survey wave with a matching comptable .docx in the sample data, so
/// this exercises the comparison orchestration mechanically: the same real project used as two
/// "waves" of one comparison row should independently reproduce the already-validated Q01
/// single-run numbers (see TabulationEngineTests.CountSingleResponse_MatchesRealLegacyReportOutput)
/// for both columns.
/// </summary>
public class ComparisonTabulationTests
{
    [Fact]
    public void RunRow_TabulatesEachColumnIndependently()
    {
        var questFile = QuestFile.Read(SampleFiles.Qst);
        var datFile = DelimitedDataFileReader.Read(SampleFiles.Dat);
        var indexResult = DataIndexBuilder.Build(questFile.Questions, datFile.ColumnLabels, datFile.Delimiter);

        var contextA = new TabulationContext
        {
            QuestionsByQid = questFile.Questions.ToDictionary(q => q.Qid),
            DataIndexByQid = indexResult.ByQid,
            RespondentData = new InMemoryRespondentMatrix(datFile.Values),
            Weights = Enumerable.Repeat(1.0, datFile.NumRespondents).ToArray(),
        };
        var contextB = new TabulationContext
        {
            QuestionsByQid = questFile.Questions.ToDictionary(q => q.Qid),
            DataIndexByQid = indexResult.ByQid,
            RespondentData = new InMemoryRespondentMatrix(datFile.Values),
            Weights = Enumerable.Repeat(1.0, datFile.NumRespondents).ToArray(),
        };

        var row = new ComparisonRow(
            ModelQid: "Q01",
            Columns:
            [
                new ComparisonColumn("2021 Wave", contextA, "Q01"),
                new ComparisonColumn("2021 Wave (again)", contextB, "Q01"),
            ]);

        var results = ComparisonTabulationEngine.RunRow(row);

        Assert.Equal(2, results.Count);
        foreach (var result in results)
        {
            Assert.Equal(402, result.CountArray[6, 0]);
            Assert.Equal(4.55, result.StatArray[1, 0], precision: 2);
        }
    }
}
