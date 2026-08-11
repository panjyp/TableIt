using TableIt.Core.IO;

namespace TableIt.Core.FileFormats;

/// <summary>
/// One respondent-data-shaped delimited text file (.dat or .wgt): a header line of
/// column labels followed by one line per respondent, split on the delimiter. Mirrors
/// larray/datarows/darray from qsetup.Frm's calcnumresp*/calcnumrespondents/parsedatatext,
/// but 0-indexed and without the VB6 global-array side effects.
/// </summary>
public sealed class DelimitedDataFile
{
    public required IReadOnlyList<string> ColumnLabels { get; init; }

    public required char Delimiter { get; init; }

    /// <summary>[respondentIndex, columnIndex], both 0-based. Empty fields are TabulationConstants.Blank.</summary>
    public required double[,] Values { get; init; }

    public int NumRespondents => Values.GetLength(0);

    public int NumColumns => Values.GetLength(1);
}

/// <summary>
/// Reads .dat/.wgt files: a header row of tab- or comma-delimited column labels, then one
/// delimited row per respondent (ported from qsetup.Frm's calcnumresp/calcnumresptab +
/// calcnumrespondents + parsedatatext/parseweighttext). Delimiter is auto-detected the same
/// way the legacy importer offers it — tab if the header contains one, comma otherwise.
/// </summary>
public static class DelimitedDataFileReader
{
    public static DelimitedDataFile Read(string path)
    {
        using var reader = new StreamReader(path, CodePages.Cp1252);

        var headerLine = reader.ReadLine()
            ?? throw new InvalidDataException($"'{path}' has no header line.");
        var delimiter = headerLine.Contains('\t') ? '\t' : ',';

        // calcnumresptab uppercases the whole header line before splitting (tab format only) -
        // qids are matched case-sensitively, so this makes tab-delimited imports effectively
        // case-insensitive while comma-delimited imports (calcnumresp) stay case-sensitive.
        if (delimiter == '\t')
        {
            headerLine = headerLine.ToUpperInvariant();
        }

        var labels = headerLine.Split(delimiter);

        var rows = new List<string[]>();
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            rows.Add(line.Split(delimiter));
        }

        var values = new double[rows.Count, labels.Length];
        for (var r = 0; r < rows.Count; r++)
        {
            var fields = rows[r];
            for (var c = 0; c < labels.Length; c++)
            {
                var field = c < fields.Length ? fields[c].Trim() : "";
                if (field.Length == 0)
                {
                    values[r, c] = TabulationConstants.Blank;
                    continue;
                }

                if (!double.TryParse(field, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
                {
                    throw new InvalidDataException(
                        $"'{path}' line {r + 2}: could not parse value '{field}' for question '{labels[c]}' (respondent row {r + 1}).");
                }

                values[r, c] = parsed;
            }
        }

        return new DelimitedDataFile { ColumnLabels = labels, Delimiter = delimiter, Values = values };
    }
}
