namespace TableIt.Core.Tabulation.Mtm;

/// <summary>
/// Ported from frmMTMOutput.frm's countMTMdata + AvgPlotData: for each line, the plotted Y
/// value at a time point is the mean of the 1-5 dial rating across every member respondent who
/// has a rating there (not a "% in state" — see MTM research notes), weighted by how many
/// respondents contributed. X is elapsed seconds, built as a stepped line (two points per time
/// point spanning its full duration) matching the legacy chart's flat-segment appearance.
/// </summary>
public static class MtmPlotCalculator
{
    public static List<MtmComputedLine> Compute(
        TabulationContext ctx,
        MtmDataFile mtmData,
        MtmSplit split,
        int tpStart,
        int tpStop,
        int sampleRateSeconds)
    {
        var result = new List<MtmComputedLine>();
        foreach (var line in split.Lines)
        {
            var membership = MtmMembership.Evaluate(ctx, split.Qid, line.Codes);
            var (x, y) = ComputeSteppedSeries(mtmData, membership, tpStart, tpStop, sampleRateSeconds);
            result.Add(new MtmComputedLine(line.Caption, x, y));
        }

        return result;
    }

    private static (double[] X, double[] Y) ComputeSteppedSeries(
        MtmDataFile mtmData,
        bool[] membership,
        int tpStart,
        int tpStop,
        int sampleRateSeconds)
    {
        var xValues = new List<double>();
        var yValues = new List<double>();

        for (var tp = tpStart; tp <= tpStop && tp < mtmData.NumTimePoints; tp++)
        {
            double sumRating = 0;
            double count = 0;
            for (var i = 0; i < mtmData.NumRespondents && i < membership.Length; i++)
            {
                if (!membership[i])
                {
                    continue;
                }

                var rating = mtmData.Values[i, tp];
                if (double.IsNaN(rating))
                {
                    continue;
                }

                sumRating += rating;
                count++;
            }

            var avg = count > 0 ? sumRating / count : 0;
            var startSeconds = (tp - tpStart) * sampleRateSeconds;
            var endSeconds = (tp - tpStart + 1) * sampleRateSeconds;

            xValues.Add(startSeconds);
            yValues.Add(avg);
            xValues.Add(endSeconds);
            yValues.Add(avg);
        }

        return (xValues.ToArray(), yValues.ToArray());
    }
}
