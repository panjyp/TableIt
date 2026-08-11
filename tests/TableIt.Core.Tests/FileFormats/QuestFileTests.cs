using TableIt.Core.FileFormats;

namespace TableIt.Core.Tests.FileFormats;

public class QuestFileTests
{
    [Fact]
    public void Read_ParsesRealSampleQuestionnaire()
    {
        var file = QuestFile.Read(SampleFiles.Qst);

        Assert.Equal(3, file.QuestVersion);
        Assert.Equal(107, file.Questions.Count);

        var first = file.Questions[0];
        Assert.Equal("STARTDATE2", first.Qid);
        Assert.Equal("Date took survey", first.QText);
        Assert.StartsWith("30=9/11/2021", first.RespList);
    }

    [Fact]
    public void WriteThenRead_RoundTripsExactly()
    {
        var original = QuestFile.Read(SampleFiles.Qst);

        var tempPath = Path.Combine(Path.GetTempPath(), $"roundtrip_{Guid.NewGuid():N}.qst");
        try
        {
            QuestFile.Write(tempPath, original);
            var roundTripped = QuestFile.Read(tempPath);

            Assert.Equal(original.Questions.Count, roundTripped.Questions.Count);
            for (var i = 0; i < original.Questions.Count; i++)
            {
                var a = original.Questions[i];
                var b = roundTripped.Questions[i];
                Assert.Equal(a.Qid, b.Qid);
                Assert.Equal(a.QText, b.QText);
                Assert.Equal(a.RespList, b.RespList);
                Assert.Equal(a.NumKeys, b.NumKeys);
                Assert.Equal(a.MaxResp, b.MaxResp);
                Assert.Equal(a.ShowMean, b.ShowMean);
                Assert.Equal(a.StatConf, b.StatConf);
            }

            var originalBytes = File.ReadAllBytes(SampleFiles.Qst);
            var roundTrippedBytes = File.ReadAllBytes(tempPath);
            Assert.Equal(originalBytes, roundTrippedBytes);
        }
        finally
        {
            File.Delete(tempPath);
        }
    }
}
