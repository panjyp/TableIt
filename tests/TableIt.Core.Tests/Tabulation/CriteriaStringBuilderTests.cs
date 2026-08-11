using TableIt.Core.FileFormats;
using TableIt.Core.Tabulation;
using TableIt.Core.Tests.FileFormats;

namespace TableIt.Core.Tests.Tabulation;

/// <summary>
/// Full-circle check for the new WinForms criteria builder: build a criteria string with
/// CriteriaStringBuilder for the exact same condition as the real Banner1-Demographics.ban's
/// "Age1/18-24" column (S1 = code 4), then tabulate Q01 against it and confirm the result
/// matches the already-validated ground truth for that column (base 4, from
/// TabulationEngineTests.CountSingleResponse_MatchesRealLegacyReportOutput).
/// </summary>
public class CriteriaStringBuilderTests
{
    [Fact]
    public void Build_ProducesACriteriaStringThatEvaluatesToTheSameMembershipAsTheRealBanFile()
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

        var s1 = questFile.Questions.Single(q => q.Qid == "S1");
        var responses = ResponseListParser.Parse(s1.RespList);
        var code4 = responses.Single(r => r.RespVal == 4);

        var builtCriteria = CriteriaStringBuilder.Build("S1", [code4], equals: true);
        var realCriteria = banFile.Banners[1].BCriteria; // "Age1/18-24" is the real .ban file's second column.
        Assert.Contains("S1 = 4", realCriteria);

        var q01 = questFile.Questions.Single(q => q.Qid == "Q01");
        var baseFilter = TabulationEngine.EvaluateBaseFilter(ctx, q01);

        var builtBanner = new List<Core.Models.Banner> { new() { CtLabel = "Built", BCriteria = builtCriteria } };
        var builtMembership = TabulationEngine.EvaluateBannerMembership(ctx, builtBanner);
        var builtResult = TabulationEngine.CountSingleResponse(ctx, q01, builtBanner, builtMembership, baseFilter);

        // Ground truth for the real "Age1/18-24" column (Banner1-Demographics.ban, index 1) is base=4.
        Assert.Equal(4, builtResult.CountArray[6, 0]);
    }
}
