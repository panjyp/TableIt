namespace TableIt.Reporting.Mtm;

/// <summary>One line in an MTM (Moment-to-Moment) dial-test chart: a respondent-percentage value at each time point.</summary>
public sealed record MtmSeries(string Name, double[] XValues, double[] YValues);
