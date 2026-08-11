using TableIt.Core.Models;

namespace TableIt.Core.Tabulation;

/// <summary>
/// Ported from banner.Frm's setsrorder/sortnetmembers/sortlhnetmembers: orders a question's
/// response rows for display. Question.DisplayOrder: 0 = response/definition order (as parsed
/// from RespList), 1 = highest-to-lowest by count, 2 = lowest-to-highest — ranked by the first
/// (Total) banner column, then applied uniformly across every column so the row order doesn't
/// change column to column.
/// </summary>
public static class ResponseDisplayOrder
{
    public static List<int> Order(IReadOnlyList<ResponseCode> responses, double[,] countArray, short displayOrder)
    {
        var indices = Enumerable.Range(0, responses.Count).ToList();
        if (displayOrder == 0)
        {
            return indices;
        }

        const int totalColumn = 0;
        const int counters = TabulationConstants.Counters;
        double ValueOf(int responseIndex) => countArray[responseIndex + 1 + counters, totalColumn];

        return displayOrder == 1
            ? indices.OrderByDescending(ValueOf).ToList()
            : indices.OrderBy(ValueOf).ToList();
    }
}
