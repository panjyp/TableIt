namespace TableIt.Core.Models;

/// <summary>
/// Ported from clsnet.Cls — a "net" grouped-response category, tree-structured via
/// Children (sub-nets) and Members (the response codes belonging to this net directly).
/// </summary>
public sealed class Net
{
    public int NetType { get; set; }
    public string NetText { get; set; } = "";
    public int Index { get; set; }
    public int DisplayOrder { get; set; }
    public List<Net> Children { get; } = new();
    public List<ResponseCode> Members { get; } = new();
}
