namespace TableIt.Data.Entities;

/// <summary>Persisted TableIt.Core.Models.Banner — one crosstab column's definition/criteria.</summary>
public sealed class BannerColumnEntity
{
    public int Id { get; set; }
    public int BannerFileId { get; set; }
    public BannerFileEntity BannerFile { get; set; } = null!;

    /// <summary>Position within the .ban file — Banner records have no natural ordering key of their own.</summary>
    public int Ordinal { get; set; }

    public short CNumber { get; set; }
    public string CtLabel { get; set; } = "";
    public string ClLabel { get; set; } = "";
    public string BCriteria { get; set; } = "";
    public short BoolIndex { get; set; }
    public bool IsDiff { get; set; }
    public short Diff1 { get; set; }
    public short Diff2 { get; set; }
    public string StatLabel { get; set; } = "";
}
