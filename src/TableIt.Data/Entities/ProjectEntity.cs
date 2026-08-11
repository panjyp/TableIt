namespace TableIt.Data.Entities;

/// <summary>One imported .qst/.dat(/.wgt) bundle — the unit "any individual table" is looked up within.</summary>
public sealed class ProjectEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public DateTime ImportedAtUtc { get; set; }
    public string SourceQstPath { get; set; } = "";
    public string SourceDatPath { get; set; } = "";

    public List<QuestionEntity> Questions { get; set; } = new();
    public List<RespondentEntity> Respondents { get; set; } = new();
    public List<BannerFileEntity> BannerFiles { get; set; } = new();
    public List<WeightSchemeEntity> WeightSchemes { get; set; } = new();
}
