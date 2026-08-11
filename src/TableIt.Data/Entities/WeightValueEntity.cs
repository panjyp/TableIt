namespace TableIt.Data.Entities;

/// <summary>One respondent's weight value for one scheme — the narrow equivalent of the legacy weightarray(respondent, scheme) matrix.</summary>
public sealed class WeightValueEntity
{
    public int Id { get; set; }
    public int ProjectId { get; set; }

    public int RespondentId { get; set; }
    public RespondentEntity Respondent { get; set; } = null!;

    public int WeightSchemeId { get; set; }
    public WeightSchemeEntity WeightScheme { get; set; } = null!;

    public double Value { get; set; }
}
