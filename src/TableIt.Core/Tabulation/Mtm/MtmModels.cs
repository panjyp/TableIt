namespace TableIt.Core.Tabulation.Mtm;

/// <summary>Ported from module1.Bas's MTMAd — the commercial/ad being tested plus its time range in time-point units (TPStart/TPStop derived from length ÷ sample rate).</summary>
public sealed record MtmAd(string Brand, string AdTitle, int LengthSeconds, int TPStart, int TPStop);

/// <summary>One plotted series: respondents matching this question+codes, e.g. "Male" for Q05=1. Ported from module1.Bas's Split.LineTitle/criteria pair.</summary>
public sealed record MtmLine(string Caption, IReadOnlyList<double> Codes);

/// <summary>Ported from module1.Bas's Split — a grouping variable/question whose values define up to 5 lines sharing one chart.</summary>
public sealed record MtmSplit(string ChartTitle, string Qid, IReadOnlyList<MtmLine> Lines);

/// <summary>One computed line ready to hand to a chart writer: elapsed-seconds X values paired with the weighted-mean-rating Y values.</summary>
public sealed record MtmComputedLine(string Caption, double[] XValues, double[] YValues);
