namespace TableIt.Data.Entities;

/// <summary>Persisted TableIt.Core.Models.BannerFile (a .ban file's header + its columns).</summary>
public sealed class BannerFileEntity
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public ProjectEntity Project { get; set; } = null!;

    public string SourceBanPath { get; set; } = "";
    public short NumColumns { get; set; }
    public short AColumn { get; set; }
    public short BNumber { get; set; }
    public int JobNumber { get; set; }
    public DateTime BDate { get; set; }
    public string Title { get; set; } = "";

    public List<BannerColumnEntity> Columns { get; set; } = new();
    public List<BannerRunEntity> Runs { get; set; } = new();
}
