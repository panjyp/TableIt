using TableIt.Core.Models;

namespace TableIt.Core.Tabulation;

/// <summary>
/// Ported from module1.Bas's countsrvals + CalcStat — single-response tabulation only
/// (countmrvals/multi-response and nets are not ported yet).
/// </summary>
public static class TabulationEngine
{
    private const int Counters = 6;

    /// <summary>All-true membership mask, for base filters/table filters that don't restrict respondents.</summary>
    public static bool[] AllRespondents(TabulationContext ctx) =>
        Enumerable.Repeat(true, ctx.RespondentData.NumRespondents).ToArray();

    /// <summary>Ported from countsrvals' basetype==3 branch: a question's own base filter, or "everyone" otherwise.</summary>
    public static bool[] EvaluateBaseFilter(TabulationContext ctx, Question question) =>
        question.BaseType == 3
            ? BaseCriteriaEvaluator.Evaluate(question.BaseCriteria, ctx)
            : AllRespondents(ctx);

    public static bool[][] EvaluateBannerMembership(TabulationContext ctx, IReadOnlyList<Banner> banners)
    {
        var result = new bool[banners.Count][];
        for (var i = 0; i < banners.Count; i++)
        {
            // Diff columns (IsDiff) have no criteria of their own in real .ban files — BCriteria
            // is empty — since they're computed by subtracting two other columns' counts rather
            // than by respondent membership. The tabulation loop skips IsDiff columns before ever
            // consulting this mask, so an empty placeholder is safe.
            result[i] = banners[i].IsDiff ? new bool[ctx.RespondentData.NumRespondents] : CriteriaEvaluator.Evaluate(banners[i].BCriteria, ctx);
        }

        return result;
    }

    public static TabulationResult CountSingleResponse(
        TabulationContext ctx,
        Question question,
        IReadOnlyList<Banner> banners,
        bool[][] bannerMembership,
        bool[] baseFilterMembership,
        bool[]? tableFilterMembership = null)
    {
        var responses = ResponseListParser.Parse(question.RespList);
        var dataIndex = ctx.DataIndexByQid[question.Qid];
        var countRowMax = responses.Count + Counters;
        var numColumns = banners.Count;
        var numRespondents = ctx.RespondentData.NumRespondents;
        tableFilterMembership ??= AllRespondents(ctx);

        var countArray = new double[countRowMax + 1, numColumns];
        var statArray = new double[7, numColumns];
        var temp = new double[countRowMax + 1];

        for (var i = 0; i < numRespondents; i++)
        {
            Array.Clear(temp);
            var respWeight = ctx.Weights[i];
            temp[0] += respWeight;

            var value = ctx.RespondentData.GetValue(i, dataIndex.StartIndex);
            var matched = false;
            for (var k = 0; k < responses.Count; k++)
            {
                if (value == responses[k].RespVal)
                {
                    temp[k + 1 + Counters] += respWeight;
                    matched = true;
                    break;
                }
            }

            if (!matched)
            {
                if (value == TabulationConstants.DontKnow) temp[1] += respWeight;
                else if (value == TabulationConstants.Refused) temp[2] += respWeight;
                else if (value == TabulationConstants.Blank) temp[4] += respWeight;
                else temp[5] += respWeight;
            }
            else
            {
                temp[6] += respWeight;
            }

            if (!baseFilterMembership[i] || !tableFilterMembership[i])
            {
                continue;
            }

            for (var col = 0; col < numColumns; col++)
            {
                if (banners[col].IsDiff || !bannerMembership[col][i])
                {
                    continue;
                }

                for (var r = 0; r <= countRowMax; r++)
                {
                    countArray[r, col] += temp[r];
                }
            }
        }

        for (var col = 0; col < numColumns; col++)
        {
            if (!banners[col].IsDiff)
            {
                continue;
            }

            var d1 = banners[col].Diff1 - 1;
            var d2 = banners[col].Diff2 - 1;
            for (var r = Counters + 1; r <= countRowMax; r++)
            {
                countArray[r, col] = countArray[r, d1] - countArray[r, d2];
            }
        }

        CalcStat(responses, banners, countArray, statArray, numColumns);

        return new TabulationResult { Responses = responses, CountArray = countArray, StatArray = statArray };
    }

    /// <summary>
    /// Ported from module1.Bas's countmrvals: a respondent's answer occupies
    /// DataIndex.NumIndex consecutive columns; each response code and net is counted at most
    /// once per respondent even if it appears in multiple of their columns (respmatch/netmatch
    /// dedup). Unlike countsrvals, this does not call CalcStat — multi-response/categorical
    /// questions don't get a scale mean in the legacy app either.
    /// </summary>
    public static TabulationResult CountMultiResponse(
        TabulationContext ctx,
        Question question,
        IReadOnlyList<Banner> banners,
        bool[][] bannerMembership,
        bool[] baseFilterMembership,
        bool[]? tableFilterMembership = null)
    {
        var responses = ResponseListParser.Parse(question.RespList);
        var nets = NetListParser.Parse(question.NetList, question.NumNets, responses);
        var dataIndex = ctx.DataIndexByQid[question.Qid];
        var speedOffset = responses.Count + Counters;
        var countRowMax = responses.Count + nets.Count + Counters;
        var numColumns = banners.Count;
        var numRespondents = ctx.RespondentData.NumRespondents;
        tableFilterMembership ??= AllRespondents(ctx);

        var countArray = new double[countRowMax + 1, numColumns];
        var statArray = new double[7, numColumns];
        var temp = new double[countRowMax + 1];
        var netMatched = new bool[nets.Count];
        var responseMatched = new bool[responses.Count];

        for (var i = 0; i < numRespondents; i++)
        {
            Array.Clear(temp);
            Array.Clear(netMatched);
            Array.Clear(responseMatched);
            var respWeight = ctx.Weights[i];
            temp[0] += respWeight;

            var multiMatch = false;
            double dkCount = 0, refusedCount = 0, blankCount = 0, invalidCount = 0;

            for (var col = dataIndex.StartIndex; col < dataIndex.StartIndex + dataIndex.NumIndex; col++)
            {
                var value = ctx.RespondentData.GetValue(i, col);
                var matched = false;

                for (var n = 0; n < nets.Count; n++)
                {
                    if (netMatched[n])
                    {
                        continue;
                    }

                    foreach (var member in nets[n].Members)
                    {
                        if (member.RespVal == value)
                        {
                            netMatched[n] = true;
                            temp[speedOffset + n + 1] += respWeight;
                            break;
                        }
                    }
                }

                for (var k = 0; k < responses.Count; k++)
                {
                    if (value == responses[k].RespVal)
                    {
                        if (!responseMatched[k])
                        {
                            temp[k + 1 + Counters] += respWeight;
                            responseMatched[k] = true;
                        }

                        matched = true;
                        multiMatch = true;
                        break;
                    }
                }

                if (!matched)
                {
                    if (value == TabulationConstants.DontKnow) { temp[1] += respWeight; dkCount += respWeight; }
                    else if (value == TabulationConstants.Refused) { temp[2] += respWeight; refusedCount += respWeight; }
                    else if (value == TabulationConstants.Blank) { temp[4] += respWeight; blankCount += respWeight; }
                    else { temp[5] += respWeight; invalidCount += respWeight; }
                }
            }

            // De-duplicate the per-column DK/Refused/Blank/Invalid tallies down to at most one
            // hit per respondent, in that priority order — ported as-is from countmrvals,
            // including its literal "> 1" comparisons against a weight-scaled accumulator
            // (exactly matches the legacy app's behavior, including under non-1.0 weights).
            if (multiMatch)
            {
                temp[1] -= dkCount;
                temp[2] -= refusedCount;
                temp[4] -= blankCount;
                temp[5] -= invalidCount;
                temp[6] += respWeight;
            }
            else if (dkCount > 0)
            {
                temp[2] -= refusedCount;
                temp[4] -= blankCount;
                temp[5] -= invalidCount;
                if (dkCount > 1)
                {
                    temp[1] += respWeight - dkCount;
                }
            }
            else if (refusedCount > 0)
            {
                temp[4] -= blankCount;
                temp[5] -= invalidCount;
                if (refusedCount > 1)
                {
                    temp[2] += respWeight - refusedCount;
                }
            }
            else if (invalidCount > 0)
            {
                temp[4] -= blankCount;
                if (invalidCount > 1)
                {
                    temp[5] += respWeight - invalidCount;
                }
            }
            else if (blankCount > 1)
            {
                temp[4] += respWeight - blankCount;
            }

            if (!baseFilterMembership[i] || !tableFilterMembership[i])
            {
                continue;
            }

            for (var bc = 0; bc < numColumns; bc++)
            {
                if (banners[bc].IsDiff || !bannerMembership[bc][i])
                {
                    continue;
                }

                for (var r = 0; r <= countRowMax; r++)
                {
                    countArray[r, bc] += temp[r];
                }
            }
        }

        for (var col = 0; col < numColumns; col++)
        {
            if (!banners[col].IsDiff)
            {
                continue;
            }

            var d1 = banners[col].Diff1 - 1;
            var d2 = banners[col].Diff2 - 1;
            for (var r = Counters + 1; r <= countRowMax; r++)
            {
                countArray[r, col] = countArray[r, d1] - countArray[r, d2];
            }
        }

        return new TabulationResult { Responses = responses, Nets = nets, CountArray = countArray, StatArray = statArray };
    }

    private static void CalcStat(
        IReadOnlyList<ResponseCode> responses,
        IReadOnlyList<Banner> banners,
        double[,] countArray,
        double[,] statArray,
        int numColumns)
    {
        for (var col = 0; col < numColumns; col++)
        {
            if (banners[col].IsDiff)
            {
                continue;
            }

            double mean = 0;
            for (var j = 0; j < responses.Count; j++)
            {
                mean += responses[j].RespVal * countArray[j + 1 + Counters, col];
            }

            if (countArray[6, col] != 0)
            {
                statArray[1, col] = mean / countArray[6, col];
            }
        }

        for (var col = 0; col < numColumns; col++)
        {
            if (banners[col].IsDiff)
            {
                continue;
            }

            double variance = 0;
            for (var j = 0; j < responses.Count; j++)
            {
                variance += Math.Pow(responses[j].RespVal - statArray[1, col], 2) * countArray[j + 1 + Counters, col];
            }

            if (countArray[6, col] > 1)
            {
                variance /= countArray[6, col] - 1;
            }

            var stdev = Math.Sqrt(variance);
            if (stdev == 0)
            {
                stdev = 0.00001; // module1.Bas: prevent a zero stdev from blowing up downstream stats.
            }

            statArray[2, col] = stdev;
            statArray[6, col] = stdev * stdev;
            if (statArray[1, col] > 0)
            {
                statArray[5, col] = statArray[2, col] / Math.Abs(statArray[1, col]) * 100;
            }

            if (countArray[6, col] > 0)
            {
                statArray[4, col] = statArray[2, col] / Math.Sqrt(countArray[6, col]);
            }
        }

        for (var col = 0; col < numColumns; col++)
        {
            if (banners[col].IsDiff)
            {
                continue;
            }

            if (countArray[6, col] <= 0)
            {
                statArray[3, col] = 0;
                continue;
            }

            double cumulative = 0;
            var j = 0;
            for (; j < responses.Count; j++)
            {
                cumulative += countArray[j + 1 + Counters, col];
                if (cumulative >= countArray[6, col] / 2)
                {
                    break;
                }
            }

            statArray[3, col] = cumulative > 0 ? responses[j].RespVal : 0;
        }
    }
}
