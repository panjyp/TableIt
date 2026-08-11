using TableIt.Core.Models;

namespace TableIt.Core.Tabulation;

/// <summary>
/// Result of one countsrvals/countmrvals(+CalcStat) run for a question against a set of banner
/// columns. Row/column indices are 0-based (VB6's countarray/statarray were already 0-based on
/// rows; only the 1-based banner-column dimension moved to 0-based here).
///
/// CountArray rows: 0=weighted base, 1=Don't Know, 2=Refused, 3=unused, 4=Blank, 5=Invalid,
/// 6=valid total, 7..(6+numResponses)=each response code in Responses order, then (for
/// multi-response questions only) one row per net in Nets order.
/// StatArray rows: 1=mean, 2=stdev, 3=median, 4=stderr, 5=CV%, 6=variance (row 0 unused) —
/// all zero for multi-response results, matching countmrvals not calling CalcStat.
/// </summary>
public sealed class TabulationResult
{
    public required IReadOnlyList<ResponseCode> Responses { get; init; }
    public IReadOnlyList<Net> Nets { get; init; } = [];
    public required double[,] CountArray { get; init; }
    public required double[,] StatArray { get; init; }
}
