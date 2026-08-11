using TableIt.Core.Models;

namespace TableIt.Core.Tabulation;

/// <summary>Everything a tabulation run needs about one project: the questionnaire, the data-column map, and the raw respondent matrix.</summary>
public sealed class TabulationContext
{
    public required IReadOnlyDictionary<string, Question> QuestionsByQid { get; init; }
    public required IReadOnlyDictionary<string, DataIndex> DataIndexByQid { get; init; }
    public required IRespondentMatrix RespondentData { get; init; }

    /// <summary>Per-respondent weight (0-based, same order as RespondentData). All 1.0 for an unweighted project.</summary>
    public required IReadOnlyList<double> Weights { get; init; }
}
