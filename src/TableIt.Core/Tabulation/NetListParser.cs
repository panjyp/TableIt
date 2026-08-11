using System.Globalization;
using TableIt.Core.Models;

namespace TableIt.Core.Tabulation;

/// <summary>
/// Ported from module1.Bas's parsenets: Question.NetList holds NumNets records, each
/// "nettype,child1,child2,...;member1,member2,...;net text\r\n" — nettype is an integer
/// (Grand Net/Net/Subnet/Sub-Subnet/Other), the child list references other nets by their
/// 1-based Index (nets are pre-created in index order before parsing so forward references
/// resolve), and the member list references response codes (matched against the question's
/// already-parsed response list). Net.Members is fully flattened at net-definition time by the
/// legacy net editor — countmrvals matches directly against Members, never recursing into
/// Children, so this parser doesn't need to (and doesn't) aggregate child nets into parents.
/// </summary>
public static class NetListParser
{
    public static List<Net> Parse(string netList, int numNets, IReadOnlyList<ResponseCode> responses)
    {
        var nets = new List<Net>(numNets);
        for (var i = 1; i <= numNets; i++)
        {
            nets.Add(new Net { Index = i });
        }

        var remaining = netList;
        for (var i = 0; i < numNets && remaining.Length > 0; i++)
        {
            var workingNet = nets[i];

            var commaPos = remaining.IndexOf(',');
            workingNet.NetType = int.Parse(remaining[..commaPos], CultureInfo.InvariantCulture);
            remaining = remaining[(commaPos + 1)..];

            var semiPos = remaining.IndexOf(';');
            var childListText = remaining[..semiPos];
            remaining = remaining[(semiPos + 1)..];
            foreach (var token in SplitNonEmpty(childListText))
            {
                var childIndex = int.Parse(token, CultureInfo.InvariantCulture);
                workingNet.Children.Add(nets[childIndex - 1]);
            }

            semiPos = remaining.IndexOf(';');
            var memberListText = remaining[..semiPos];
            remaining = remaining[(semiPos + 1)..];
            foreach (var token in SplitNonEmpty(memberListText))
            {
                var code = double.Parse(token, NumberStyles.Float, CultureInfo.InvariantCulture);
                var response = responses.FirstOrDefault(r => r.RespVal == code);
                if (response is not null)
                {
                    workingNet.Members.Add(response);
                }
            }

            var crlfPos = remaining.IndexOf("\r\n", StringComparison.Ordinal);
            workingNet.NetText = crlfPos >= 0 ? remaining[..crlfPos] : remaining;
            remaining = crlfPos >= 0 ? remaining[(crlfPos + 2)..] : "";
        }

        return nets;
    }

    private static IEnumerable<string> SplitNonEmpty(string text) =>
        text.Length == 0 ? [] : text.Split(',');
}
