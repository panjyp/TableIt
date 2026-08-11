using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TableIt.Core.FileFormats;
using TableIt.Core.Tabulation;
using TableIt.Core.Tests.FileFormats;
using TableIt.Data;
using TableIt.Data.Import;

namespace TableIt.Core.Tests.Tabulation;

/// <summary>
/// The real sample project has no .wgt file, so these use a synthetic weight file layered on
/// top of the real .qst/.dat/.ban — uniform/known weights let the expected numbers be derived
/// exactly rather than eyeballed, while still exercising the full import -> load -> tabulate
/// pipeline end to end.
/// </summary>
public class WeightedTabulationTests : IDisposable
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"weights_{Guid.NewGuid():N}.db");
    private readonly TableItDbContext _db;

    public WeightedTabulationTests()
    {
        var options = new DbContextOptionsBuilder<TableItDbContext>().UseSqlite($"Data Source={_dbPath}").Options;
        _db = new TableItDbContext(options);
        _db.Database.EnsureCreated();
    }

    [Fact]
    public void UniformWeight_ScalesTheTotalBaseExactly()
    {
        var respondentCount = DelimitedDataFileReader.Read(SampleFiles.Dat).NumRespondents;
        var wgtPath = WriteSyntheticWeightFile(respondentCount, uniformWeight: 2.0);
        try
        {
            var import = ProjectImporter.Import(_db, "weighted-project", SampleFiles.Qst, SampleFiles.Dat, [SampleFiles.Ban], wgtPath);
            Assert.Empty(import.Warnings);

            var scheme = _db.WeightSchemes.Single(s => s.ProjectId == import.ProjectId);
            var weightedCtx = ProjectLoader.LoadTabulationContext(_db, import.ProjectId, scheme.Id);
            var unweightedCtx = ProjectLoader.LoadTabulationContext(_db, import.ProjectId);

            var banFile = BanFile.Read(SampleFiles.Ban);
            var bannerColumns = banFile.Banners;
            var q01 = weightedCtx.QuestionsByQid["Q01"];

            var weightedBaseFilter = TabulationEngine.EvaluateBaseFilter(weightedCtx, q01);
            var weightedBannerMembership = TabulationEngine.EvaluateBannerMembership(weightedCtx, bannerColumns);
            var weightedResult = TabulationEngine.CountSingleResponse(weightedCtx, q01, bannerColumns, weightedBannerMembership, weightedBaseFilter);

            var unweightedBaseFilter = TabulationEngine.EvaluateBaseFilter(unweightedCtx, q01);
            var unweightedBannerMembership = TabulationEngine.EvaluateBannerMembership(unweightedCtx, bannerColumns);
            var unweightedResult = TabulationEngine.CountSingleResponse(unweightedCtx, q01, bannerColumns, unweightedBannerMembership, unweightedBaseFilter);

            // Every respondent weighted at 2.0 must exactly double every count versus the unweighted run.
            for (var col = 0; col < bannerColumns.Count; col++)
            {
                Assert.Equal(unweightedResult.CountArray[0, col] * 2, weightedResult.CountArray[0, col], precision: 6);
                Assert.Equal(unweightedResult.CountArray[6, col] * 2, weightedResult.CountArray[6, col], precision: 6);
            }
        }
        finally
        {
            File.Delete(wgtPath);
        }
    }

    [Fact]
    public void ZeroWeight_AbortsImportOfTheWholeFile()
    {
        var respondentCount = DelimitedDataFileReader.Read(SampleFiles.Dat).NumRespondents;
        var wgtPath = Path.Combine(Path.GetTempPath(), $"zero_{Guid.NewGuid():N}.wgt");
        var lines = new List<string> { "SCHEME1" };
        for (var i = 0; i < respondentCount; i++)
        {
            lines.Add(i == 5 ? "0" : "1.0"); // one zero weight, matching the legacy all-or-nothing rejection.
        }
        File.WriteAllLines(wgtPath, lines);

        try
        {
            var import = ProjectImporter.Import(_db, "zero-weight-project", SampleFiles.Qst, SampleFiles.Dat, [], wgtPath);

            Assert.Contains(import.Warnings, w => w.Contains("zero/blank weight"));
            Assert.Empty(_db.WeightSchemes.Where(s => s.ProjectId == import.ProjectId));
        }
        finally
        {
            File.Delete(wgtPath);
        }
    }

    [Fact]
    public void MismatchedRowCount_AbortsImport()
    {
        var wgtPath = Path.Combine(Path.GetTempPath(), $"mismatch_{Guid.NewGuid():N}.wgt");
        File.WriteAllLines(wgtPath, ["SCHEME1", "1.0", "1.0"]); // far fewer rows than the real project's respondents.

        try
        {
            var import = ProjectImporter.Import(_db, "mismatch-project", SampleFiles.Qst, SampleFiles.Dat, [], wgtPath);

            Assert.Contains(import.Warnings, w => w.Contains("weights were not imported"));
            Assert.Empty(_db.WeightSchemes.Where(s => s.ProjectId == import.ProjectId));
        }
        finally
        {
            File.Delete(wgtPath);
        }
    }

    private static string WriteSyntheticWeightFile(int respondentCount, double uniformWeight)
    {
        var path = Path.Combine(Path.GetTempPath(), $"synthetic_{Guid.NewGuid():N}.wgt");
        var lines = new List<string> { "UNIFORM" };
        lines.AddRange(Enumerable.Repeat(uniformWeight.ToString(System.Globalization.CultureInfo.InvariantCulture), respondentCount));
        File.WriteAllLines(path, lines);
        return path;
    }

    public void Dispose()
    {
        _db.Dispose();
        SqliteConnection.ClearAllPools();
        File.Delete(_dbPath);
    }
}
