namespace TableIt.Core;

/// <summary>Sentinel values from module1.Bas used throughout the raw respondent data matrix.</summary>
public static class TabulationConstants
{
    public const double DontKnow = -1;
    public const double Refused = -2;
    public const double Invalid = -999;
    public const double Blank = -888;

    /// <summary>countarray/statarray's fixed header rows (module1.Bas's COUNTERS constant): base, DK, Refused, unused, Blank, Invalid.</summary>
    public const int Counters = 6;
}
