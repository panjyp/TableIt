using Microsoft.EntityFrameworkCore;
using TableIt.Core.Models;
using TableIt.Core.Tabulation;
using TableIt.Data.Entities;

namespace TableIt.Data.Import;

/// <summary>
/// Loads one project's questionnaire + full respondent matrix from SQLite into the in-memory
/// shape TableIt.Core.Tabulation needs — the "load once per project session" step that lets
/// the actual tabulation hot loop run against plain arrays instead of the database.
/// </summary>
public static class ProjectLoader
{
    /// <summary>weightSchemeId null = unweighted (every respondent gets weight 1.0), matching module1.Bas's weightarray column 0.</summary>
    public static TabulationContext LoadTabulationContext(TableItDbContext db, int projectId, int? weightSchemeId = null)
    {
        var questionEntities = db.Questions.AsNoTracking().Where(q => q.ProjectId == projectId).ToList();
        var questionsByQid = questionEntities.ToDictionary(e => e.Qid, ToQuestionModel);

        var dataIndexByQid = questionEntities
            .Where(e => e.DataStartIndex >= 0)
            .ToDictionary(e => e.Qid, e => new DataIndex { StartIndex = (short)e.DataStartIndex, NumIndex = (short)e.DataNumIndex });

        var respondents = db.Respondents.AsNoTracking()
            .Where(r => r.ProjectId == projectId)
            .OrderBy(r => r.RowNumber)
            .Select(r => r.Id)
            .ToList();
        var respondentIndexById = new Dictionary<int, int>(respondents.Count);
        for (var i = 0; i < respondents.Count; i++)
        {
            respondentIndexById[respondents[i]] = i;
        }

        var numColumns = (db.ResponseValues.AsNoTracking().Where(v => v.ProjectId == projectId).Max(v => (int?)v.ColumnIndex) ?? -1) + 1;
        var matrix = new double[respondents.Count, numColumns];

        foreach (var value in db.ResponseValues.AsNoTracking().Where(v => v.ProjectId == projectId))
        {
            matrix[respondentIndexById[value.RespondentId], value.ColumnIndex] = value.Value;
        }

        var weights = weightSchemeId is int schemeId
            ? LoadWeights(db, schemeId, respondentIndexById)
            : Enumerable.Repeat(1.0, respondents.Count).ToArray();

        return new TabulationContext
        {
            QuestionsByQid = questionsByQid,
            DataIndexByQid = dataIndexByQid,
            RespondentData = new InMemoryRespondentMatrix(matrix),
            Weights = weights,
        };
    }

    private static double[] LoadWeights(TableItDbContext db, int weightSchemeId, Dictionary<int, int> respondentIndexById)
    {
        var weights = new double[respondentIndexById.Count];
        Array.Fill(weights, 1.0);
        foreach (var value in db.WeightValues.AsNoTracking().Where(v => v.WeightSchemeId == weightSchemeId))
        {
            weights[respondentIndexById[value.RespondentId]] = value.Value;
        }

        return weights;
    }

    public static Question ToQuestionModel(QuestionEntity e) => new()
    {
        Qid = e.Qid,
        QType = e.QType,
        VarName = e.VarName,
        QText = e.QText,
        NumKeys = e.NumKeys,
        MaxResp = e.MaxResp,
        RespList = e.RespList,
        NumNets = e.NumNets,
        NetList = e.NetList,
        BaseType = e.BaseType,
        BaseCriteria = e.BaseCriteria,
        Percent = e.Percent,
        TopBox = e.TopBox,
        BottomBox = e.BottomBox,
        ShowMean = e.ShowMean,
        ShowMedian = e.ShowMedian,
        ShowStdev = e.ShowStdev,
        ShowStdErr = e.ShowStdErr,
        MeanDiff = e.MeanDiff,
        PropDiff = e.PropDiff,
        PropDiffCol = e.PropDiffCol,
        TbDiff = e.TbDiff,
        StatConf = e.StatConf,
        DkIn = e.DkIn,
        RefIn = e.RefIn,
        DisplayOrder = e.DisplayOrder,
        DisplayOrderList = e.DisplayOrderList,
        OmitZeroes = e.OmitZeroes,
        ShowCv = e.ShowCv,
        ShowMode = e.ShowMode,
        ShowVariance = e.ShowVariance,
        GroupName = e.GroupName,
    };

    public static Banner ToBannerModel(BannerColumnEntity e) => new()
    {
        CNumber = e.CNumber,
        CtLabel = e.CtLabel,
        ClLabel = e.ClLabel,
        BCriteria = e.BCriteria,
        BoolIndex = e.BoolIndex,
        IsDiff = e.IsDiff,
        Diff1 = e.Diff1,
        Diff2 = e.Diff2,
        StatLabel = e.StatLabel,
    };
}
