namespace TableIt.Data.Entities;

/// <summary>
/// One completed tabulation run for a banner: the generated .docx and a JSON snapshot of the
/// computed counts/percents/stats, keyed by project+banner so reopening a previously-run table
/// is a row lookup instead of a recompute — this is what makes "any individual table quickly
/// accessed" real.
/// </summary>
public sealed class BannerRunEntity
{
    public int Id { get; set; }
    public int ProjectId { get; set; }

    public int BannerFileId { get; set; }
    public BannerFileEntity BannerFile { get; set; } = null!;

    public DateTime RunAtUtc { get; set; }
    public string DocxPath { get; set; } = "";

    /// <summary>JSON-serialized per-question count/percent/stat results, for instant redisplay without recomputation.</summary>
    public string ResultsJson { get; set; } = "";
}
