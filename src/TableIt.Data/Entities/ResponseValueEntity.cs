namespace TableIt.Data.Entities;

/// <summary>
/// One respondent's raw value in one data column — the narrow equivalent of the legacy
/// darray(respondent, column) matrix. ProjectId is denormalized alongside ColumnIndex so a
/// single question's column(s) can be loaded for every respondent without joining through
/// RespondentEntity first.
/// </summary>
public sealed class ResponseValueEntity
{
    public int Id { get; set; }
    public int ProjectId { get; set; }

    public int RespondentId { get; set; }
    public RespondentEntity Respondent { get; set; } = null!;

    /// <summary>0-based column index, matching DelimitedDataFile.Values and QuestionEntity.DataStartIndex.</summary>
    public int ColumnIndex { get; set; }

    public double Value { get; set; }
}
