namespace TableIt.Core.Tabulation;

/// <summary>
/// Ported from banner.Frm's CountTopBox/CountBottomBox: sums the top N (or bottom N) response
/// rows' *already-rounded display percentages* — in whatever order ResponseDisplayOrder
/// produced — for a single banner column. Summing the rounded per-row percentages (rather than
/// summing raw counts and rounding once) matches the legacy output exactly; the two aren't
/// equivalent whenever the individual rows' fractional percentages straddle a rounding
/// boundary. This is the entire "question groups" collapse feature: frmGroup.frm just
/// batch-sets TopBox/BottomBox (and DisplayOrder, Percent, base filter, stat flags) onto every
/// question in a named group at once — there's no separate group-level tabulation or combined
/// table (see research notes on Question.GroupName), so the actual computation is exactly this.
/// </summary>
public static class TopBottomBoxCalculator
{
    public static double SumTopBoxPercent(IReadOnlyList<int> orderedResponseIndices, double[,] countArray, int col, int topBox)
    {
        return SumPercent(orderedResponseIndices.Take(topBox), countArray, col);
    }

    public static double SumBottomBoxPercent(IReadOnlyList<int> orderedResponseIndices, double[,] countArray, int col, int bottomBox)
    {
        return SumPercent(orderedResponseIndices.TakeLast(bottomBox), countArray, col);
    }

    private static double SumPercent(IEnumerable<int> responseIndices, double[,] countArray, int col)
    {
        var validTotal = countArray[6, col];
        double sum = 0;
        foreach (var responseIndex in responseIndices)
        {
            var raw = countArray[responseIndex + 1 + TabulationConstants.Counters, col];
            sum += validTotal > 0 ? Math.Round(raw / validTotal * 100) : 0;
        }

        return sum;
    }
}
