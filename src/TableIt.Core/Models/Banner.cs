namespace TableIt.Core.Models;

/// <summary>
/// Ported 1:1 from the VB6 "banner" UDT in module1.Bas — one crosstab column's
/// definition/criteria. Field order matches the binary .ban record layout exactly.
/// </summary>
public sealed class Banner
{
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
