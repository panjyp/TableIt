using TableIt.Core.Models;

namespace TableIt.Core.Tabulation;

/// <summary>
/// Builds a criteria string in the format CriteriaEvaluator understands — the inverse of
/// reading a .ban file's BCriteria field. Shared by the WinForms criteria-builder UI and
/// anything else that needs to construct rather than just evaluate a criteria string.
/// </summary>
public static class CriteriaStringBuilder
{
    public const string All = "ALL";

    public static string Build(string qid, IEnumerable<ResponseCode> codes, bool equals)
    {
        var op = equals ? "=" : "<>";
        var delimiter = equals ? "|" : ",";
        var segments = codes.Select(c => $"{c.RespVal} {c.RespText}");
        return $"{qid} {op} {string.Join(delimiter, segments)}";
    }
}
