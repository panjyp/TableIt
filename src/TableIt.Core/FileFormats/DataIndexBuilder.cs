using TableIt.Core.Models;

namespace TableIt.Core.FileFormats;

public sealed class DataIndexResult
{
    /// <summary>Column range (0-based, into DelimitedDataFile.Values) for each matched question, keyed by qid.</summary>
    public required IReadOnlyDictionary<string, DataIndex> ByQid { get; init; }

    /// <summary>Column labels that couldn't be matched to a question, or questions missing from the data file — surfaced instead of silently dropped, mirroring qsetup.Frm's taberror.log.</summary>
    public required IReadOnlyList<string> Warnings { get; init; }
}

/// <summary>
/// Maps a .dat/.wgt file's header row to question column ranges: ported from
/// qsetup.Frm's calcnumresp (comma format) / calcnumresptab (tab format). A
/// multi-response question occupies `MaxResp` consecutive columns; for tab-delimited
/// files those columns share the base qid as a substring (e.g. "IS3", "IS3MR02",
/// "IS3MR03"), for comma-delimited files they repeat the exact qid.
/// </summary>
public static class DataIndexBuilder
{
    public static DataIndexResult Build(IReadOnlyList<Question> questions, IReadOnlyList<string> columnLabels, char delimiter)
    {
        var tabFormat = delimiter == '\t';
        var byQid = new Dictionary<string, Question>(questions.Count);
        foreach (var q in questions)
        {
            byQid[q.Qid] = q;
        }

        var result = new Dictionary<string, DataIndex>();
        var warnings = new List<string>();

        var i = 0;
        while (i < columnLabels.Count)
        {
            var label = columnLabels[i];
            if (!byQid.TryGetValue(label, out var question))
            {
                warnings.Add($"'{label}' not found in questionnaire");
                i++;
                continue;
            }

            var groupMatches = true;
            for (var j = 1; j < question.MaxResp; j++)
            {
                if (i + j >= columnLabels.Count)
                {
                    groupMatches = false;
                    warnings.Add($"'{label}' expects {question.MaxResp} multi-response columns but the data file ends early");
                    break;
                }

                var candidate = columnLabels[i + j];
                var sameGroup = tabFormat
                    ? candidate.Contains(label, StringComparison.Ordinal)
                    : candidate == label;
                if (!sameGroup)
                {
                    groupMatches = false;
                    warnings.Add($"'{label}' is a multi-response question but column {i + j} ('{candidate}') doesn't continue its group");
                    break;
                }
            }

            if (groupMatches)
            {
                result[question.Qid] = new DataIndex { StartIndex = (short)i, NumIndex = question.MaxResp };
                i += question.MaxResp;
            }
            else
            {
                i++;
            }
        }

        foreach (var q in questions)
        {
            if (!result.ContainsKey(q.Qid))
            {
                warnings.Add($"'{q.Qid}' is missing from the data file");
            }
        }

        return new DataIndexResult { ByQid = result, Warnings = warnings };
    }
}
