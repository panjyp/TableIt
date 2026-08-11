using TableIt.Core.Models;

namespace TableIt.Core.Tabulation;

/// <summary>
/// Ported from banner.Frm's group-building code (the block right before runbanners calls
/// CalcMeanDiffStat): groups banner columns into contiguous runs sharing the same CtLabel (top
/// label) — e.g. the four "Age1" sub-columns become one significance-test family. Only runs
/// with more than one column are kept (a lone column, like "Total", can't have a within-group
/// difference), and only runs starting at or after <paramref name="aColumn"/> (BannerFile.AColumn
/// from the .ban file) are included. Columns are 1-based to match the legacy numbering that
/// the Chr(65 + column - LetterStart) significance-letter arithmetic depends on.
/// </summary>
public static class BannerGroupBuilder
{
    public static List<BannerGroup> Build(IReadOnlyList<Banner> banners, int aColumn)
    {
        var groups = new List<BannerGroup>();
        var runStart = 1;

        for (var i = 0; i < banners.Count; i++)
        {
            var isLastInRun = i == banners.Count - 1 || banners[i + 1].CtLabel != banners[i].CtLabel;
            if (!isLastInRun)
            {
                continue;
            }

            var runLength = i - (runStart - 1) + 1;
            if (runLength > 1 && aColumn <= runStart)
            {
                groups.Add(new BannerGroup { StartColumn = (short)runStart, EndColumn = (short)(runStart + runLength - 1) });
            }

            runStart = i + 2; // 1-based index of the next run's first column.
        }

        return groups;
    }
}
