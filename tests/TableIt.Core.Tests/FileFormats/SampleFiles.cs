namespace TableIt.Core.Tests.FileFormats;

/// <summary>Real project files under TableIt!\ used as manual/automated test fixtures — there's no synthetic sample data, per CLAUDE.md.</summary>
internal static class SampleFiles
{
    private static readonly string Root = @"D:\TableIt!\Tableit2023\TableIt!";

    public static string Qst => Path.Combine(Root, "2021 NBF Survey.qst");
    public static string Dat => Path.Combine(Root, "2021 NBF_Final.dat");
    public static string Ban => Path.Combine(Root, "Banner1 - Demographics.ban");
    public static string Docx => Path.Combine(Root, "Banner1 - Demographics.docx");
}
