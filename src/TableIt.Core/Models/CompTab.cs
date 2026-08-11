namespace TableIt.Core.Models;

/// <summary>Ported from the VB6 "comptab" UDT — maps a question to its comparison-model counterpart for comptable.frm.</summary>
public sealed class CompTab
{
    public string Qid { get; set; } = "";
    public short Index { get; set; }
    public string ModelQid { get; set; } = "";
    public short ModelIndex { get; set; }
}
