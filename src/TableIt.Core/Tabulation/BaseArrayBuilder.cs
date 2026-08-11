using TableIt.Core.Models;

namespace TableIt.Core.Tabulation;

/// <summary>
/// Ported from module1.Bas's fillbasearray: the percenting denominator per banner column,
/// which depends on the question's BaseType (0/3 = valid-response total, 1 = raw weighted
/// base including invalid/blank, 2 = sum of just the named response codes), optionally with
/// Don't Know / Refused counts folded back in.
/// </summary>
public static class BaseArrayBuilder
{
    public static double[] Build(Question question, IReadOnlyList<Banner> banners, double[,] countArray, int numResponses)
    {
        var basearray = new double[banners.Count];
        for (var col = 0; col < banners.Count; col++)
        {
            if (banners[col].IsDiff)
            {
                continue;
            }

            basearray[col] = question.BaseType switch
            {
                0 or 3 => countArray[6, col],
                1 => countArray[0, col],
                2 => SumResponseRows(countArray, col, numResponses),
                _ => 0,
            };

            if (question.DkIn && question.BaseType != 1)
            {
                basearray[col] += countArray[1, col];
            }

            if (question.RefIn && question.BaseType != 1)
            {
                basearray[col] += countArray[2, col];
            }
        }

        return basearray;
    }

    private static double SumResponseRows(double[,] countArray, int col, int numResponses)
    {
        double sum = 0;
        for (var j = 0; j < numResponses; j++)
        {
            sum += countArray[j + 1 + TabulationConstants.Counters, col];
        }

        return sum;
    }
}
