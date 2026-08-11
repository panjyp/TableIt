namespace TableIt.Core.Tabulation.Mtm;

/// <summary>
/// Ported from frmMTMOutput.frm's checkMTMmembership/inlist: a respondent belongs to an MTM
/// line if their single-column answer to the split's question is one of the line's codes. This
/// is simpler than the full CriteriaEvaluator — MTM lines are always a single-response question
/// checked against exactly one raw data column, no "QID = ..." text parsing or multi-response
/// column scanning.
/// </summary>
public static class MtmMembership
{
    public static bool[] Evaluate(TabulationContext ctx, string qid, IReadOnlyList<double> codes)
    {
        var numRespondents = ctx.RespondentData.NumRespondents;
        var result = new bool[numRespondents];

        if (!ctx.DataIndexByQid.TryGetValue(qid, out var dataIndex))
        {
            throw new InvalidOperationException($"MTM split references unknown question '{qid}'.");
        }

        for (var i = 0; i < numRespondents; i++)
        {
            var value = ctx.RespondentData.GetValue(i, dataIndex.StartIndex);
            result[i] = codes.Contains(value);
        }

        return result;
    }
}
