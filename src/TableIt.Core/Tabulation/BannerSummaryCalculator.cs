using TableIt.Core.Models;

namespace TableIt.Core.Tabulation;

/// <summary>One row (or group header) of a banner summary table.</summary>
public sealed record BannerSummaryRow(string Label, bool IsGroupHeader, int? BannerColumnIndex);

/// <summary>
/// Ported from banner.Frm's addbansum/countbansum (bansumpercent.Frm just toggles percent vs.
/// raw-count display). Not a per-question rollup: it's a single table, built once per report,
/// cross-tabulating the banner's own columns against each other — cell (row, col) is the
/// (weighted) count of respondents who satisfy BOTH the row-column's and the col-column's
/// criteria, i.e. a segment-overlap matrix. Row 0 is each column's own base.
/// </summary>
public static class BannerSummaryCalculator
{
    /// <summary>Row 0 = base per column; rows 1..N = banner column (1-based) AND'd against each other column.</summary>
    public static double[,] ComputeCounts(IReadOnlyList<Banner> banners, bool[][] bannerMembership, IReadOnlyList<double> weights)
    {
        var n = banners.Count;
        var counts = new double[n + 1, n];
        var numRespondents = weights.Count;

        for (var col = 0; col < n; col++)
        {
            if (banners[col].IsDiff)
            {
                continue;
            }

            for (var i = 0; i < numRespondents; i++)
            {
                if (!bannerMembership[col][i])
                {
                    continue;
                }

                counts[0, col] += weights[i];

                for (var row = 0; row < n; row++)
                {
                    if (banners[row].IsDiff || !bannerMembership[row][i])
                    {
                        continue;
                    }

                    counts[row + 1, col] += weights[i];
                }
            }
        }

        // Diff columns: subtract two other columns' already-computed counts (every row, including base).
        for (var col = 0; col < n; col++)
        {
            if (!banners[col].IsDiff)
            {
                continue;
            }

            var d1 = banners[col].Diff1 - 1;
            var d2 = banners[col].Diff2 - 1;
            for (var row = 0; row <= n; row++)
            {
                counts[row, col] = counts[row, d1] - counts[row, d2];
            }
        }

        // Diff rows: same, across every column (now including the fixed-up diff columns above).
        for (var row = 0; row < n; row++)
        {
            if (!banners[row].IsDiff)
            {
                continue;
            }

            var d1 = banners[row].Diff1 - 1;
            var d2 = banners[row].Diff2 - 1;
            for (var col = 0; col < n; col++)
            {
                counts[row + 1, col] = counts[d1 + 1, col] - counts[d2 + 1, col];
            }
        }

        return counts;
    }

    /// <summary>Percent of each column's own base (counts[0,col]), matching countbansum's PercentArray.</summary>
    public static double PercentOf(double[,] counts, int row, int col)
    {
        var b = counts[0, col];
        return b > 0 ? counts[row, col] / b * 100 : 0;
    }

    /// <summary>
    /// One display row per banner column, with a group header row inserted whenever 2+
    /// consecutive columns share a CtLabel (top label) — mirrors addbansum's toplabelindex loop.
    /// </summary>
    public static List<BannerSummaryRow> BuildDisplayRows(IReadOnlyList<Banner> banners)
    {
        var rows = new List<BannerSummaryRow>();
        var i = 0;
        while (i < banners.Count)
        {
            var runEnd = i;
            while (runEnd + 1 < banners.Count && banners[runEnd + 1].CtLabel == banners[i].CtLabel)
            {
                runEnd++;
            }

            if (runEnd == i)
            {
                rows.Add(new BannerSummaryRow(banners[i].CtLabel, IsGroupHeader: false, i));
            }
            else
            {
                rows.Add(new BannerSummaryRow(banners[i].CtLabel, IsGroupHeader: true, null));
                for (var j = i; j <= runEnd; j++)
                {
                    rows.Add(new BannerSummaryRow(banners[j].ClLabel, IsGroupHeader: false, j));
                }
            }

            i = runEnd + 1;
        }

        return rows;
    }
}
