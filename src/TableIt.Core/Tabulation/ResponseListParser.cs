using System.Globalization;
using TableIt.Core.Models;

namespace TableIt.Core.Tabulation;

/// <summary>
/// Ported from module1.Bas's parseresps: Question.RespList is CRLF-separated "code=label"
/// lines. Skips the legacy float-precision rounding fixup (module1.Bas lines 903-908, a
/// display-precision workaround for decimal-coded responses) — not needed for integer-coded
/// response sets like the ones in the real sample data.
/// </summary>
public static class ResponseListParser
{
    public static List<ResponseCode> Parse(string respList)
    {
        var result = new List<ResponseCode>();
        var lines = respList.Split("\r\n");
        foreach (var line in lines)
        {
            if (line.Length < 2)
            {
                continue;
            }

            var eq = line.IndexOf('=');
            if (eq <= 0)
            {
                continue;
            }

            result.Add(new ResponseCode
            {
                RespVal = double.Parse(line[..eq], NumberStyles.Float, CultureInfo.InvariantCulture),
                RespText = line[(eq + 1)..],
            });
        }

        return result;
    }
}
