namespace TableIt.Data.Entities;

/// <summary>One row of the imported .dat file.</summary>
public sealed class RespondentEntity
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public ProjectEntity Project { get; set; } = null!;

    /// <summary>1-based position in the original .dat file (matches the legacy darray row index).</summary>
    public int RowNumber { get; set; }

    public List<ResponseValueEntity> Values { get; set; } = new();
}
