using MathNet.Numerics.Distributions;
using TableIt.Core.Models;

namespace TableIt.Core.Tabulation;

/// <summary>
/// Ported from module1.Bas's CalcMeanDiffStat: for each banner group (a family of columns
/// sharing a top label, from BannerGroupBuilder), runs a one-way ANOVA to decide whether any
/// column in the group differs significantly from the others, then — if so — pairwise Welch
/// t-tests between every column pair in the group, assigning significance letters (each
/// column's StatLabel accumulates the letter of every other column it's significantly
/// different from). Uses MathNet.Numerics' FisherSnedecor/StudentT distributions in place of
/// the legacy code's Excel-hosted Application.FDist/Application.TDist calls.
/// </summary>
public static class SignificanceTesting
{
    public static void CalcMeanDiffStat(
        Question question,
        IReadOnlyList<ResponseCode> responses,
        IList<Banner> banners,
        IList<BannerGroup> bannerGroups,
        double[,] countArray,
        double[,] statArray,
        int letterStart)
    {
        if (bannerGroups.Count == 0)
        {
            return;
        }

        var critVal = question.StatConf switch
        {
            0 => 0.05,
            1 => 0.10,
            2 => 0.15,
            _ => 0.05,
        };

        foreach (var group in bannerGroups)
        {
            group.SigDiff = RunAnova(responses, banners, countArray, statArray, group, critVal);
        }

        foreach (var banner in banners)
        {
            banner.StatLabel = "";
        }

        foreach (var group in bannerGroups)
        {
            if (!group.SigDiff)
            {
                continue;
            }

            for (var j = group.StartColumn; j < group.EndColumn; j++)
            {
                if (banners[j - 1].IsDiff)
                {
                    continue;
                }

                for (var k = j + 1; k <= group.EndColumn; k++)
                {
                    if (banners[k - 1].IsDiff)
                    {
                        continue;
                    }

                    if (IsPairSignificant(statArray, countArray, j, k, critVal))
                    {
                        banners[j - 1].StatLabel += (char)(65 + k - letterStart);
                        banners[k - 1].StatLabel += (char)(65 + j - letterStart);
                    }
                }
            }
        }
    }

    private static bool RunAnova(
        IReadOnlyList<ResponseCode> responses,
        IList<Banner> banners,
        double[,] countArray,
        double[,] statArray,
        BannerGroup group,
        double critVal)
    {
        double wgVar = 0, mean = 0, grandBase = 0, bgDf = 0;
        for (var k = group.StartColumn; k <= group.EndColumn; k++)
        {
            var col = k - 1;
            if (banners[col].IsDiff)
            {
                continue;
            }

            bgDf += 1;
            wgVar += Math.Pow(statArray[2, col], 2) * (countArray[6, col] - 1);
            for (var j = 0; j < responses.Count; j++)
            {
                mean += responses[j].RespVal * countArray[j + 1 + TabulationConstants.Counters, col];
            }

            grandBase += countArray[6, col];
        }

        if (grandBase != 0)
        {
            mean /= grandBase;
        }

        bgDf -= 1;

        double bgVar = 0, wgDf = 0;
        for (var k = group.StartColumn; k <= group.EndColumn; k++)
        {
            var col = k - 1;
            if (banners[col].IsDiff)
            {
                continue;
            }

            wgDf += countArray[6, col] - 1;
            bgVar += Math.Pow(statArray[1, col] - mean, 2) * countArray[6, col];
        }

        if (wgDf != 0)
        {
            wgVar /= wgDf;
        }

        if (bgDf != 0)
        {
            bgVar /= bgDf;
        }

        if (wgDf < 1)
        {
            wgDf = 1;
        }

        double pValue;
        if (wgVar > 0 && wgDf > 0 && bgDf > 0)
        {
            var f = bgVar / wgVar;
            pValue = 1 - FisherSnedecor.CDF(bgDf, wgDf, f); // Excel Application.FDist(f, bgdf, wgdf)
        }
        else
        {
            pValue = 1;
        }

        return pValue < critVal;
    }

    /// <summary>
    /// Ported from banner.Frm's CalcPropDiffStat: tests whether the proportion choosing one
    /// specific response (or net) — countArray row <paramref name="row"/> — differs
    /// significantly across the columns of each banner group. Groups with 3+ non-zero-base
    /// columns use the Marascuilo procedure (simultaneous pairwise comparison via a chi-square
    /// critical range); groups with exactly 2 (or reduced to 2 because fewer than 3 columns
    /// have a non-zero base) fall back to a two-proportion z-test. Mutates each Banner's
    /// StatLabel — reset to "" at the start of every call, since the legacy app calls this once
    /// per printed response row and reads the labels back out immediately.
    /// </summary>
    public static void CalcPropDiffStat(
        Question question,
        IList<Banner> banners,
        IList<BannerGroup> bannerGroups,
        double[,] countArray,
        double[] basearray,
        int row,
        int letterStart,
        bool noMarascuilo = false)
    {
        var statConfidence = question.StatConf; // 0/1/2 -> 95%/90%/85%

        foreach (var banner in banners)
        {
            banner.StatLabel = "";
        }

        foreach (var group in bannerGroups)
        {
            var startCol = group.StartColumn;
            var endCol = group.EndColumn;
            if (banners[endCol - 1].IsDiff)
            {
                endCol -= 1;
            }

            var nonZeroCount = 0;
            for (var j = startCol; j <= endCol; j++)
            {
                if (basearray[j - 1] > 0)
                {
                    nonZeroCount++;
                }
            }

            if (nonZeroCount < 2)
            {
                continue;
            }

            var maraTwoCol = false;
            if (!noMarascuilo && endCol - startCol > 1)
            {
                if (nonZeroCount < 3)
                {
                    maraTwoCol = true;
                    short tmpStart = 0, tmpEnd = 0;
                    for (var j = startCol; j <= endCol; j++)
                    {
                        if (basearray[j - 1] <= 0)
                        {
                            continue;
                        }

                        if (tmpStart == 0)
                        {
                            tmpStart = j;
                        }
                        else
                        {
                            tmpEnd = j;
                        }
                    }

                    startCol = tmpStart;
                    endCol = tmpEnd;
                }
                else
                {
                    RunMarascuilo(banners, countArray, basearray, startCol, endCol, nonZeroCount, statConfidence, row, letterStart);
                    continue;
                }
            }

            if (endCol - startCol == 1 || maraTwoCol || noMarascuilo)
            {
                if (!question.Percent)
                {
                    return; // matches the legacy "Exit Sub" — aborts the whole procedure, not just this group.
                }

                RunTwoProportionZTest(question, banners, countArray, basearray, startCol, endCol, row, letterStart);
            }
        }
    }

    private static void RunMarascuilo(
        IList<Banner> banners,
        double[,] countArray,
        double[] basearray,
        int startCol,
        int endCol,
        int nonZeroCount,
        int statConfidence,
        int row,
        int letterStart)
    {
        var chi = Math.Sqrt(ChiSquareCritical(statConfidence, nonZeroCount));

        for (var j = startCol; j <= endCol; j++)
        {
            for (var k = startCol; k <= endCol; k++)
            {
                if (j == k)
                {
                    continue;
                }

                // PercentArray(row, col) is countArray[row,col]/basearray[col]*100; p1/p2 divide that back by 100.
                var p1 = countArray[row, j - 1] / basearray[j - 1];
                var p2 = countArray[row, k - 1] / basearray[k - 1];
                if (p1 == 0) p1 = 0.000001;
                if (p2 == 0) p2 = 0.000001;

                var baseJ = basearray[j - 1] != 0 ? basearray[j - 1] : 0.000001;
                var baseK = basearray[k - 1] != 0 ? basearray[k - 1] : 0.000001;
                var critRange = p1 * (1 - p1) / baseJ + p2 * (1 - p2) / baseK;
                critRange = Math.Sqrt(critRange) * chi;

                if (Math.Abs(p1 - p2) > critRange)
                {
                    banners[k - 1].StatLabel += (char)(65 + j - letterStart);
                }
            }
        }
    }

    private static void RunTwoProportionZTest(
        Question question,
        IList<Banner> banners,
        double[,] countArray,
        double[] basearray,
        int startCol,
        int endCol,
        int row,
        int letterStart)
    {
        var critVal2 = question.StatConf switch
        {
            0 => 0.05,
            1 => 0.10,
            2 => 0.15,
            _ => 0.05,
        };

        var p2 = countArray[row, startCol - 1] / basearray[startCol - 1];
        var p1 = countArray[row, endCol - 1] / basearray[endCol - 1];
        var base2 = basearray[startCol - 1];
        var base1 = basearray[endCol - 1];

        if (p1 == 0) p1 = 0.00001;
        if (p2 == 0) p2 = 0.00001;

        double z;
        if (base1 != 0 && base2 != 0)
        {
            z = p1 * (1 - p1) / base1 + p2 * (1 - p2) / base2;
        }
        else if (base1 != 0)
        {
            z = p1 * (1 - p1) / base1;
        }
        else if (base2 != 0)
        {
            z = p2 * (1 - p2) / base2;
        }
        else
        {
            z = 0;
        }

        z = Math.Sqrt(z);
        if (z != 0)
        {
            z = 1 / z;
        }

        z = (p1 - p2) * z;
        var zval = 2 * (1 - Normal.CDF(0, 1, Math.Abs(z)));

        if (zval < critVal2 && base1 != 0 && base2 != 0)
        {
            banners[startCol - 1].StatLabel += (char)(65 + endCol - letterStart);
            banners[endCol - 1].StatLabel += (char)(65 + startCol - letterStart);
        }
    }

    /// <summary>
    /// Ported from module1.Bas's AssignMara: a chi-square critical-value lookup, replaced with
    /// MathNet.Numerics' inverse CDF instead of the legacy hardcoded 3x25 table (the values are
    /// exactly the standard chi-square critical values at df=1..25). The 85% confidence row
    /// (statConfIndex 2) was never populated in the original (mara(3,*) is all zeros) — that's
    /// preserved here rather than "fixed", since a real 85% table would change which
    /// differences the Marascuilo procedure flags as significant versus the legacy app.
    /// </summary>
    private static double ChiSquareCritical(int statConfIndex, int degreesOfFreedom)
    {
        if (statConfIndex == 2)
        {
            return 0;
        }

        var p = statConfIndex == 0 ? 0.95 : 0.90;
        return ChiSquared.InvCDF(degreesOfFreedom, p);
    }

    private static bool IsPairSignificant(double[,] statArray, double[,] countArray, int j, int k, double critVal)
    {
        var colJ = j - 1;
        var colK = k - 1;
        double pValue;

        if (countArray[6, colJ] == 0 || countArray[6, colK] == 0)
        {
            pValue = critVal;
        }
        else
        {
            var t = Math.Sqrt(Math.Pow(statArray[2, colJ], 2) / countArray[6, colJ] + Math.Pow(statArray[2, colK], 2) / countArray[6, colK]);
            if (statArray[1, colJ] - statArray[1, colK] != 0)
            {
                t /= statArray[1, colJ] - statArray[1, colK];
            }

            if (t != 0)
            {
                t = 1 / t;
            }

            var n = countArray[6, colJ] + countArray[6, colK];
            if (n > 3)
            {
                // Excel Application.TDist(x, df, tails:=2) — two-tailed p-value; the legacy code
                // rounds the t-statistic to the nearest integer before looking it up (ported
                // as-is, quirk and all). VB6's Round() is round-half-to-even, matching C#'s
                // default Math.Round rounding mode, so no MidpointRounding override is needed.
                var df = n - 2;
                var roundedAbsT = Math.Abs(Math.Round(t));
                pValue = 2 * (1 - StudentT.CDF(0, 1, df, roundedAbsT));
            }
            else
            {
                pValue = critVal + 1;
            }
        }

        return pValue < critVal;
    }
}
