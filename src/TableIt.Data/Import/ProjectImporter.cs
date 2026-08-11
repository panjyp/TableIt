using TableIt.Core.FileFormats;
using TableIt.Core.Models;
using TableIt.Data.Entities;

namespace TableIt.Data.Import;

public sealed class ImportResult
{
    public required int ProjectId { get; init; }
    public required IReadOnlyList<string> Warnings { get; init; }
}

/// <summary>
/// Parses a .qst/.dat(/.ban...) project via TableIt.Core's file-format readers and persists it
/// into SQLite: this is the one-time cost that lets every later "open this table" be a row
/// lookup instead of a re-parse. Respondent values are inserted in batches inside a single
/// transaction with change tracking off, since a real project can be hundreds of thousands of
/// (respondent, column) cells.
/// </summary>
public static class ProjectImporter
{
    private const int BatchSize = 20_000;

    public static ImportResult Import(
        TableItDbContext db,
        string name,
        string qstPath,
        string datPath,
        IReadOnlyList<string> banPaths,
        string? wgtPath = null)
    {
        var questFile = QuestFile.Read(qstPath);
        var datFile = DelimitedDataFileReader.Read(datPath);
        var indexResult = DataIndexBuilder.Build(questFile.Questions, datFile.ColumnLabels, datFile.Delimiter);

        using var transaction = db.Database.BeginTransaction();
        db.ChangeTracker.AutoDetectChangesEnabled = false;

        var project = new ProjectEntity
        {
            Name = name,
            ImportedAtUtc = DateTime.UtcNow,
            SourceQstPath = qstPath,
            SourceDatPath = datPath,
        };
        db.Projects.Add(project);
        db.SaveChanges();

        db.Questions.AddRange(questFile.Questions.Select(q => ToEntity(q, project.Id, indexResult)));
        db.SaveChanges();

        ImportRespondents(db, project.Id, datFile);

        foreach (var banPath in banPaths)
        {
            ImportBanner(db, project.Id, banPath);
        }

        var warnings = indexResult.Warnings.ToList();
        if (wgtPath is not null)
        {
            warnings.AddRange(ImportWeights(db, project.Id, wgtPath, datFile.NumRespondents));
        }

        db.ChangeTracker.AutoDetectChangesEnabled = true;
        transaction.Commit();

        return new ImportResult { ProjectId = project.Id, Warnings = warnings };
    }

    private static QuestionEntity ToEntity(Question q, int projectId, DataIndexResult indexResult)
    {
        var dataIndex = indexResult.ByQid.GetValueOrDefault(q.Qid);
        return new QuestionEntity
        {
            ProjectId = projectId,
            Qid = q.Qid,
            QType = q.QType,
            VarName = q.VarName,
            QText = q.QText,
            NumKeys = q.NumKeys,
            MaxResp = q.MaxResp,
            RespList = q.RespList,
            NumNets = q.NumNets,
            NetList = q.NetList,
            BaseType = q.BaseType,
            BaseCriteria = q.BaseCriteria,
            Percent = q.Percent,
            TopBox = q.TopBox,
            BottomBox = q.BottomBox,
            ShowMean = q.ShowMean,
            ShowMedian = q.ShowMedian,
            ShowStdev = q.ShowStdev,
            ShowStdErr = q.ShowStdErr,
            MeanDiff = q.MeanDiff,
            PropDiff = q.PropDiff,
            PropDiffCol = q.PropDiffCol,
            TbDiff = q.TbDiff,
            StatConf = q.StatConf,
            DkIn = q.DkIn,
            RefIn = q.RefIn,
            DisplayOrder = q.DisplayOrder,
            DisplayOrderList = q.DisplayOrderList,
            OmitZeroes = q.OmitZeroes,
            ShowCv = q.ShowCv,
            ShowMode = q.ShowMode,
            ShowVariance = q.ShowVariance,
            GroupName = q.GroupName,
            // -1 sentinel: this question wasn't found in the data file's header (see indexResult.Warnings).
            DataStartIndex = dataIndex?.StartIndex ?? -1,
            DataNumIndex = dataIndex?.NumIndex ?? 0,
        };
    }

    private static void ImportRespondents(TableItDbContext db, int projectId, DelimitedDataFile datFile)
    {
        var respondentsPerBatch = Math.Max(BatchSize / Math.Max(datFile.NumColumns, 1), 1);

        for (var batchStart = 0; batchStart < datFile.NumRespondents; batchStart += respondentsPerBatch)
        {
            var batchEnd = Math.Min(batchStart + respondentsPerBatch, datFile.NumRespondents);

            var respondents = new RespondentEntity[batchEnd - batchStart];
            for (var r = batchStart; r < batchEnd; r++)
            {
                respondents[r - batchStart] = new RespondentEntity { ProjectId = projectId, RowNumber = r + 1 };
            }

            db.Respondents.AddRange(respondents);
            db.SaveChanges();

            var values = new List<ResponseValueEntity>((batchEnd - batchStart) * datFile.NumColumns);
            for (var r = batchStart; r < batchEnd; r++)
            {
                var respondentId = respondents[r - batchStart].Id;
                for (var c = 0; c < datFile.NumColumns; c++)
                {
                    values.Add(new ResponseValueEntity
                    {
                        ProjectId = projectId,
                        RespondentId = respondentId,
                        ColumnIndex = c,
                        Value = datFile.Values[r, c],
                    });
                }
            }

            db.ResponseValues.AddRange(values);
            db.SaveChanges();

            db.ChangeTracker.Clear();
            db.ChangeTracker.AutoDetectChangesEnabled = false;
        }
    }

    /// <summary>
    /// Ported from qsetup.Frm's wcalcnumrespondents + parseweighttext: the .wgt row count must
    /// match the .dat respondent count, and — faithfully matching the legacy all-or-nothing
    /// behavior — a single zero/blank weight value anywhere in the file aborts loading the
    /// whole file rather than just that respondent.
    /// </summary>
    private static List<string> ImportWeights(TableItDbContext db, int projectId, string wgtPath, int expectedRespondentCount)
    {
        var warnings = new List<string>();
        var wgtFile = DelimitedDataFileReader.Read(wgtPath);

        if (wgtFile.NumRespondents != expectedRespondentCount)
        {
            warnings.Add(
                $"'{wgtPath}' has {wgtFile.NumRespondents} rows but the project has {expectedRespondentCount} respondents — weights were not imported.");
            return warnings;
        }

        for (var r = 0; r < wgtFile.NumRespondents; r++)
        {
            for (var c = 0; c < wgtFile.NumColumns; c++)
            {
                if (wgtFile.Values[r, c] == 0)
                {
                    warnings.Add($"'{wgtPath}' has a zero/blank weight (row {r + 1}, '{wgtFile.ColumnLabels[c]}') — weights were not imported.");
                    return warnings;
                }
            }
        }

        var schemes = new WeightSchemeEntity[wgtFile.NumColumns];
        for (var c = 0; c < wgtFile.NumColumns; c++)
        {
            schemes[c] = new WeightSchemeEntity { ProjectId = projectId, Name = wgtFile.ColumnLabels[c], Ordinal = c };
        }
        db.WeightSchemes.AddRange(schemes);
        db.SaveChanges();

        var respondentIds = db.Respondents
            .Where(r => r.ProjectId == projectId)
            .OrderBy(r => r.RowNumber)
            .Select(r => r.Id)
            .ToList();

        var respondentsPerBatch = Math.Max(BatchSize / Math.Max(wgtFile.NumColumns, 1), 1);
        for (var batchStart = 0; batchStart < wgtFile.NumRespondents; batchStart += respondentsPerBatch)
        {
            var batchEnd = Math.Min(batchStart + respondentsPerBatch, wgtFile.NumRespondents);
            var values = new List<WeightValueEntity>((batchEnd - batchStart) * wgtFile.NumColumns);
            for (var r = batchStart; r < batchEnd; r++)
            {
                for (var c = 0; c < wgtFile.NumColumns; c++)
                {
                    values.Add(new WeightValueEntity
                    {
                        ProjectId = projectId,
                        RespondentId = respondentIds[r],
                        WeightSchemeId = schemes[c].Id,
                        Value = wgtFile.Values[r, c],
                    });
                }
            }

            db.WeightValues.AddRange(values);
            db.SaveChanges();
            db.ChangeTracker.Clear();
            db.ChangeTracker.AutoDetectChangesEnabled = false;
        }

        return warnings;
    }

    private static void ImportBanner(TableItDbContext db, int projectId, string banPath)
    {
        var banFile = BanFile.Read(banPath);
        var bannerFile = new BannerFileEntity
        {
            ProjectId = projectId,
            SourceBanPath = banPath,
            NumColumns = banFile.NumColumns,
            AColumn = banFile.AColumn,
            BNumber = banFile.BNumber,
            JobNumber = banFile.JobNumber,
            BDate = banFile.BDate,
            Title = banFile.Title,
        };
        db.BannerFiles.Add(bannerFile);
        db.SaveChanges();

        var ordinal = 0;
        foreach (var b in banFile.Banners)
        {
            db.BannerColumns.Add(new BannerColumnEntity
            {
                BannerFileId = bannerFile.Id,
                Ordinal = ordinal++,
                CNumber = b.CNumber,
                CtLabel = b.CtLabel,
                ClLabel = b.ClLabel,
                BCriteria = b.BCriteria,
                BoolIndex = b.BoolIndex,
                IsDiff = b.IsDiff,
                Diff1 = b.Diff1,
                Diff2 = b.Diff2,
                StatLabel = b.StatLabel,
            });
        }

        db.SaveChanges();
    }
}
