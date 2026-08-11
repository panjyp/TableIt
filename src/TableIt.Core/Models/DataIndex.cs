namespace TableIt.Core.Models;

/// <summary>Ported from the VB6 "dataindex" UDT — maps a question to its column range in the respondent data matrix.</summary>
public sealed class DataIndex
{
    public short StartIndex { get; set; }
    public short NumIndex { get; set; }
}
