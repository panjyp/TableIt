namespace TableIt.Core.Models;

/// <summary>
/// Ported 1:1 from the VB6 "question" UDT in module1.Bas (the current, v3 schema).
/// Field order matches the binary .qst record layout exactly - see BinaryVbReader/Writer.
/// </summary>
public sealed class Question
{
    public string Qid { get; set; } = "";
    public short QType { get; set; }
    public string VarName { get; set; } = "";
    public string QText { get; set; } = "";
    public short NumKeys { get; set; }
    public short MaxResp { get; set; }
    public string RespList { get; set; } = "";
    public short NumNets { get; set; }
    public string NetList { get; set; } = "";
    public short BaseType { get; set; }
    public string BaseCriteria { get; set; } = "";
    public bool Percent { get; set; }
    public short TopBox { get; set; }
    public short BottomBox { get; set; }
    public bool ShowMean { get; set; }
    public bool ShowMedian { get; set; }
    public bool ShowStdev { get; set; }
    public bool ShowStdErr { get; set; }
    public bool MeanDiff { get; set; }
    public bool PropDiff { get; set; }
    public bool PropDiffCol { get; set; }
    public bool TbDiff { get; set; }
    public short StatConf { get; set; }
    public bool DkIn { get; set; }
    public bool RefIn { get; set; }
    public short DisplayOrder { get; set; }
    public string DisplayOrderList { get; set; } = "";
    public bool OmitZeroes { get; set; }
    public bool ShowCv { get; set; }
    public bool ShowMode { get; set; }
    public bool ShowVariance { get; set; }
    public string GroupName { get; set; } = "";
}
