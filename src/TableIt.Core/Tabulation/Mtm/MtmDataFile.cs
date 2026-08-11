using TableIt.Core.IO;

namespace TableIt.Core.Tabulation.Mtm;

/// <summary>
/// The raw dial-test trace: one row per respondent, one rating per time point. This is a
/// completely separate file from the survey's .dat — see openmtmdatafile (frmMTMOutput.frm) —
/// not derived from darray.
/// </summary>
public sealed class MtmDataFile
{
    /// <summary>[respondentIndex, timePoint], both 0-based. double.NaN where the respondent has no rating at that time point (the "0" character).</summary>
    public required double[,] Values { get; init; }

    public int NumRespondents => Values.GetLength(0);

    public int NumTimePoints => Values.GetLength(1);
}

/// <summary>
/// Reads the MTM dial-test data file: ported from frmMTMOutput.frm's openmtmdatafile. Each line
/// is one respondent, one character per time point on a 1-5 scale encoded as letters (A=5 down
/// to E=1, matching a typical "very positive".."very negative" dial), with "0" meaning no
/// rating recorded at that time point.
/// </summary>
public static class MtmDataFileReader
{
    private static readonly Dictionary<char, double> RatingByChar = new()
    {
        ['A'] = 5,
        ['B'] = 4,
        ['C'] = 3,
        ['D'] = 2,
        ['E'] = 1,
    };

    public static MtmDataFile Read(string path)
    {
        using var reader = new StreamReader(path, CodePages.Cp1252);

        var lines = new List<string>();
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            lines.Add(line);
        }

        var numTimePoints = lines.Count == 0 ? 0 : lines.Max(l => l.Length);
        var values = new double[lines.Count, numTimePoints];

        for (var r = 0; r < lines.Count; r++)
        {
            for (var t = 0; t < numTimePoints; t++)
            {
                var ch = t < lines[r].Length ? char.ToUpperInvariant(lines[r][t]) : '0';
                values[r, t] = RatingByChar.TryGetValue(ch, out var rating) ? rating : double.NaN;
            }
        }

        return new MtmDataFile { Values = values };
    }
}
