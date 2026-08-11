namespace TableIt.Core.Models;

/// <summary>Ported from the VB6 "bannergroup" UDT — a contiguous run of banner columns treated as one significance-test family.</summary>
public sealed class BannerGroup
{
    public short StartColumn { get; set; }
    public short EndColumn { get; set; }
    public char StartChar { get; set; }
    public bool SigDiff { get; set; }
}
