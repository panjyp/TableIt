using System.Globalization;

namespace TableIt.Core.Tabulation;

/// <summary>
/// Evaluates a banner-column or base-filter criteria string into a per-respondent membership
/// mask. Ported from the primary-set half of banner.Frm's parsebancriteria — the format
/// observed in real .ban files is "QID = code label|code label|..." (OR'd codes) or
/// "QID &lt;&gt; code label,code label,..." (none of these codes), plus the literal "ALL".
///
/// Also handles the two-set derived-set grammar, "(primary set) AND (primary set)" / "...OR...":
/// every real-world example found across the sample data (2020/2021/2022 client projects, the
/// original developer's own SignificanceIssue01 test banners) is exactly this shape — two
/// parenthesized primary sets, never nested and never combined with AND NOT/IS NOT/3+ sets — so
/// that's what's supported. Anything more complex throws NotSupportedException rather than
/// silently producing a wrong answer.
/// </summary>
public static class CriteriaEvaluator
{
    public static bool[] Evaluate(string criteria, TabulationContext ctx)
    {
        var trimmed = criteria.Trim();
        var numRespondents = ctx.RespondentData.NumRespondents;

        if (trimmed.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            return Enumerable.Repeat(true, numRespondents).ToArray();
        }

        if (trimmed.Contains('('))
        {
            return EvaluateTwoSetExpression(criteria, trimmed, ctx);
        }

        return EvaluatePrimarySet(criteria, trimmed, ctx);
    }

    private static bool[] EvaluateTwoSetExpression(string originalCriteria, string trimmed, TabulationContext ctx)
    {
        const string andSeparator = ") AND (";
        const string orSeparator = ") OR (";

        var andPos = trimmed.IndexOf(andSeparator, StringComparison.Ordinal);
        var orPos = trimmed.IndexOf(orSeparator, StringComparison.Ordinal);
        var isAnd = andPos >= 0 && (orPos < 0 || andPos < orPos);
        var separatorPos = isAnd ? andPos : orPos;

        if (separatorPos < 0 || !trimmed.StartsWith('(') || !trimmed.EndsWith(')'))
        {
            throw new NotSupportedException(
                $"Criteria '{originalCriteria}' uses derived-set grammar beyond a single '(set) AND (set)' / '(set) OR (set)' pair (nesting, AND NOT, IS NOT, or 3+ sets), which isn't ported yet.");
        }

        var leftText = trimmed[1..separatorPos];
        var rightText = trimmed[(separatorPos + (isAnd ? andSeparator.Length : orSeparator.Length))..^1];

        if (leftText.Contains('(') || rightText.Contains('('))
        {
            throw new NotSupportedException($"Criteria '{originalCriteria}' has nested derived sets, which isn't ported yet.");
        }

        var left = EvaluatePrimarySet(originalCriteria, leftText, ctx);
        var right = EvaluatePrimarySet(originalCriteria, rightText, ctx);

        var result = new bool[ctx.RespondentData.NumRespondents];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = isAnd ? left[i] && right[i] : left[i] || right[i];
        }

        return result;
    }

    private static bool[] EvaluatePrimarySet(string originalCriteria, string trimmed, TabulationContext ctx)
    {
        var numRespondents = ctx.RespondentData.NumRespondents;
        var (op, qid, codesText) = SplitCriteria(trimmed);
        if (!ctx.DataIndexByQid.TryGetValue(qid, out var dataIndex))
        {
            throw new InvalidOperationException($"Criteria '{originalCriteria}' references unknown question '{qid}'.");
        }

        var codes = ParseCodes(codesText, op == "=");
        var result = new bool[numRespondents];
        for (var i = 0; i < numRespondents; i++)
        {
            // The referenced question can itself be multi-response (e.g. "(Q32 = 1 ...) OR (Q32 =
            // 8 ...)" where Q32 has up to 9 answer columns) — check every one of its columns, not
            // just the first, matching BaseCriteriaEvaluator's already-correct approach for the
            // same situation in a question's own base filter.
            var isListed = false;
            for (var col = dataIndex.StartIndex; col < dataIndex.StartIndex + dataIndex.NumIndex; col++)
            {
                if (codes.Contains(ctx.RespondentData.GetValue(i, col)))
                {
                    isListed = true;
                    break;
                }
            }

            result[i] = op == "=" ? isListed : !isListed;
        }

        return result;
    }

    private static (string Op, string Qid, string CodesText) SplitCriteria(string criteria)
    {
        var eqPos = criteria.IndexOf(" = ", StringComparison.Ordinal);
        var nePos = criteria.IndexOf(" <> ", StringComparison.Ordinal);

        if (eqPos >= 0 && (nePos < 0 || eqPos < nePos))
        {
            return ("=", criteria[..eqPos].Trim(), criteria[(eqPos + 3)..]);
        }

        if (nePos >= 0)
        {
            return ("<>", criteria[..nePos].Trim(), criteria[(nePos + 4)..]);
        }

        throw new NotSupportedException($"Unrecognized criteria format: '{criteria}'");
    }

    /// <summary>Each segment is "code label text"; only the leading numeric token is the response code.</summary>
    private static List<double> ParseCodes(string codesText, bool equalsOperator)
    {
        var delimiter = equalsOperator ? '|' : ',';
        var codes = new List<double>();
        foreach (var segment in codesText.Split(delimiter))
        {
            var trimmedSegment = segment.Trim();
            if (trimmedSegment.Length == 0)
            {
                continue;
            }

            var spaceIndex = trimmedSegment.IndexOf(' ');
            var codeToken = spaceIndex > 0 ? trimmedSegment[..spaceIndex] : trimmedSegment;
            if (double.TryParse(codeToken, NumberStyles.Float, CultureInfo.InvariantCulture, out var code))
            {
                codes.Add(code);
            }
        }

        return codes;
    }
}
