using System.Globalization;
using TableIt.Core.Models;

namespace TableIt.Core.Tabulation;

/// <summary>Inverse of NetListParser — ported from module1.Bas's combnets. Writes flat nets (no child sub-nets), matching every net in the real sample data.</summary>
public static class NetListWriter
{
    public static string Write(IReadOnlyList<Net> nets)
    {
        var text = "";
        foreach (var net in nets)
        {
            var members = string.Join(',', net.Members.Select(m => m.RespVal.ToString(CultureInfo.InvariantCulture)));
            text += $"{net.NetType},;{members};{net.NetText}\r\n";
        }

        return text;
    }
}
