using System.Globalization;

namespace TableIt.Core.Tabulation;

/// <summary>
/// Evaluates a question's own base-filter string (Question.BaseCriteria, set via
/// basefilter.Frm) — ported from module1.Bas's parsebasecriteria. This is a different, simpler
/// format than banner-column criteria: comma-delimited fields where field[0] is unused by the
/// matching logic itself, field[1] is the referenced qid, and the rest are response codes
/// (OR'd together). Unlike CriteriaEvaluator, matching checks every one of the referenced
/// question's answer columns (DataIndex.NumIndex of them), not just the first — the referenced
/// question can itself be multi-response (e.g. "12,Q05A,12" filters on any of Q05A's up-to-12
/// answer columns containing code 12).
/// </summary>
public static class BaseCriteriaEvaluator
{
    public static bool[] Evaluate(string baseCriteria, TabulationContext ctx)
    {
        var fields = baseCriteria.Split(',');
        if (fields.Length < 3)
        {
            throw new NotSupportedException($"Unrecognized base criteria format: '{baseCriteria}'");
        }

        var qid = fields[1];
        if (!ctx.DataIndexByQid.TryGetValue(qid, out var dataIndex))
        {
            throw new InvalidOperationException($"Base criteria '{baseCriteria}' references unknown question '{qid}'.");
        }

        var codes = fields.Skip(2)
            .Select(f => double.Parse(f, NumberStyles.Float, CultureInfo.InvariantCulture))
            .ToArray();

        var numRespondents = ctx.RespondentData.NumRespondents;
        var result = new bool[numRespondents];
        for (var i = 0; i < numRespondents; i++)
        {
            for (var col = dataIndex.StartIndex; col < dataIndex.StartIndex + dataIndex.NumIndex; col++)
            {
                if (codes.Contains(ctx.RespondentData.GetValue(i, col)))
                {
                    result[i] = true;
                    break;
                }
            }
        }

        return result;
    }
}
