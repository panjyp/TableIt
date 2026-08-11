namespace TableIt.Core.Models;

/// <summary>
/// The full contents of a .ban file: header fields (from banner.Frm's savebanners/
/// getbanners) plus the numColumns banner records that follow.
/// </summary>
public sealed class BannerFile
{
    public short NumColumns { get; set; }
    public short AColumn { get; set; }
    public short BNumber { get; set; }
    public int JobNumber { get; set; }
    public DateTime BDate { get; set; }
    public string Title { get; set; } = "";
    public List<Banner> Banners { get; } = new();
}
