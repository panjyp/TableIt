using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TableIt.Core;
using TableIt.Core.FileFormats;
using TableIt.Data;
using TableIt.Data.Import;

namespace TableIt.Core.Tests.FileFormats;

public class ProjectImporterTests : IDisposable
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"import_{Guid.NewGuid():N}.db");
    private readonly TableItDbContext _db;

    public ProjectImporterTests()
    {
        var options = new DbContextOptionsBuilder<TableItDbContext>()
            .UseSqlite($"Data Source={_dbPath}")
            .Options;
        _db = new TableItDbContext(options);
        _db.Database.EnsureCreated();
    }

    [Fact]
    public void Import_PersistsRealSampleProjectEndToEnd()
    {
        var result = ProjectImporter.Import(
            _db,
            name: "2021 NBF Survey",
            qstPath: SampleFiles.Qst,
            datPath: SampleFiles.Dat,
            banPaths: [SampleFiles.Ban]);

        Assert.Empty(result.Warnings);

        var project = _db.Projects.Single(p => p.Id == result.ProjectId);
        Assert.Equal("2021 NBF Survey", project.Name);

        var questionCount = _db.Questions.Count(q => q.ProjectId == result.ProjectId);
        Assert.Equal(107, questionCount);

        var s3 = _db.Questions.Single(q => q.ProjectId == result.ProjectId && q.Qid == "S3");
        Assert.True(s3.DataStartIndex >= 0);
        Assert.Equal(12, s3.DataNumIndex);

        var respondentCount = _db.Respondents.Count(r => r.ProjectId == result.ProjectId);
        Assert.True(respondentCount > 0);

        var expectedColumnCount = DelimitedDataFileReader.Read(SampleFiles.Dat).NumColumns;
        var valueCount = _db.ResponseValues.Count(v => v.ProjectId == result.ProjectId);
        Assert.Equal(respondentCount * expectedColumnCount, valueCount);

        var bannerFile = _db.BannerFiles.Single(b => b.ProjectId == result.ProjectId);
        Assert.Equal(16, bannerFile.NumColumns);
        Assert.Contains("Banner 1 - Demographics", bannerFile.Title);

        var columns = _db.BannerColumns.Where(c => c.BannerFileId == bannerFile.Id).OrderBy(c => c.Ordinal).ToList();
        Assert.Equal(16, columns.Count);
        Assert.Equal("Total", columns[0].CtLabel);
        Assert.Equal("ALL", columns[0].BCriteria);

        // Spot-check one respondent's value for the first data column (STARTDATE2) round-trips correctly.
        var firstRespondent = _db.Respondents.Single(r => r.ProjectId == result.ProjectId && r.RowNumber == 1);
        var firstValue = _db.ResponseValues.Single(v => v.RespondentId == firstRespondent.Id && v.ColumnIndex == 0);
        Assert.NotEqual(TabulationConstants.Blank, firstValue.Value);
    }

    public void Dispose()
    {
        _db.Dispose();
        SqliteConnection.ClearAllPools();
        File.Delete(_dbPath);
    }
}
