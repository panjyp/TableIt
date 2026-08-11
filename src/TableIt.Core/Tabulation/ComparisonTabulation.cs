using TableIt.Core.Models;

namespace TableIt.Core.Tabulation;

/// <summary>
/// One column of a comparison table (comptable.frm) — a single survey wave/project's data plus
/// which of its own qids answers this comparison row. Waves commonly use different qids for
/// the "same" conceptual question (e.g. "Q1" one year, "Q01" the next), which is exactly what
/// CompTab's per-row mapping resolves.
/// </summary>
public sealed record ComparisonColumn(string ColumnLabel, TabulationContext Context, string Qid);

/// <summary>One row of a comparison table: the same conceptual question, tabulated once per wave/column.</summary>
public sealed record ComparisonRow(string ModelQid, IReadOnlyList<ComparisonColumn> Columns);

/// <summary>
/// Ported from comptable.frm's comparison engine: unlike a regular banner (one dataset, many
/// criteria-defined columns), a comparison table has one dataset PER COLUMN — comptabarray maps
/// each (column, row) pair to that column's own qid for the row's conceptual question, all
/// sharing a "model" qid used as the row's reference identity (module1.Bas's parsecomptab).
/// The actual per-column tabulation math is identical to a regular banner run against a single
/// "ALL"-criteria column, so this reuses TabulationEngine rather than re-implementing counting.
///
/// Lower confidence than the rest of this port: there's no second real survey wave with a
/// matching comptable .docx output in the sample data to verify against, so this is a faithful
/// reading of comptable.frm's data model rather than something checked against known-good
/// legacy output the way the rest of the engine has been.
/// </summary>
public static class ComparisonTabulationEngine
{
    public static IReadOnlyList<TabulationResult> RunRow(ComparisonRow row)
    {
        var results = new List<TabulationResult>(row.Columns.Count);
        foreach (var column in row.Columns)
        {
            var question = column.Context.QuestionsByQid[column.Qid];
            var baseFilter = TabulationEngine.EvaluateBaseFilter(column.Context, question);
            var allColumn = new List<Banner> { new() { CNumber = 1, CtLabel = column.ColumnLabel, BCriteria = "ALL" } };
            var membership = TabulationEngine.EvaluateBannerMembership(column.Context, allColumn);

            var result = question.QType == 0
                ? TabulationEngine.CountSingleResponse(column.Context, question, allColumn, membership, baseFilter)
                : TabulationEngine.CountMultiResponse(column.Context, question, allColumn, membership, baseFilter);

            results.Add(result);
        }

        return results;
    }
}
