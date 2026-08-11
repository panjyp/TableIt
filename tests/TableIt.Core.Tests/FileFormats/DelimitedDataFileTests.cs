using TableIt.Core.FileFormats;

namespace TableIt.Core.Tests.FileFormats;

public class DelimitedDataFileTests
{
    [Fact]
    public void Read_ParsesRealSampleDatFile()
    {
        var file = DelimitedDataFileReader.Read(SampleFiles.Dat);

        Assert.Equal("STARTDATE2", file.ColumnLabels[0]);
        Assert.True(file.NumRespondents > 0);
        Assert.Equal(file.ColumnLabels.Count, file.NumColumns);
    }

    [Fact]
    public void DataIndexBuilder_MatchesRealSampleHeaderToQuestionnaire()
    {
        var questFile = QuestFile.Read(SampleFiles.Qst);
        var datFile = DelimitedDataFileReader.Read(SampleFiles.Dat);

        var result = DataIndexBuilder.Build(questFile.Questions, datFile.ColumnLabels, '\t');

        Assert.True(result.ByQid.ContainsKey("STARTDATE2"));
        Assert.Equal(0, result.ByQid["STARTDATE2"].StartIndex);
        Assert.Equal(1, result.ByQid["STARTDATE2"].NumIndex);

        var s3 = questFile.Questions.Single(q => q.Qid == "S3");
        Assert.True(result.ByQid.ContainsKey("S3"));
        Assert.Equal(s3.MaxResp, result.ByQid["S3"].NumIndex);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void Read_ParsesSyntheticTabDelimitedWeightFile()
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"weights_{Guid.NewGuid():N}.wgt");
        File.WriteAllText(tempPath, "SCHEME1\tSCHEME2\r\n1.25\t0.80\r\n0.90\t1.10\r\n\t1.00\r\n");
        try
        {
            var file = DelimitedDataFileReader.Read(tempPath);

            Assert.Equal(["SCHEME1", "SCHEME2"], file.ColumnLabels);
            Assert.Equal(3, file.NumRespondents);
            Assert.Equal(1.25, file.Values[0, 0]);
            Assert.Equal(0.80, file.Values[0, 1]);
            Assert.Equal(TableIt.Core.TabulationConstants.Blank, file.Values[2, 0]);
        }
        finally
        {
            File.Delete(tempPath);
        }
    }
}
