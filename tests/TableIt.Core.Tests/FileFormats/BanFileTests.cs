using TableIt.Core.FileFormats;

namespace TableIt.Core.Tests.FileFormats;

public class BanFileTests
{
    [Fact]
    public void Read_ParsesRealSampleBanner()
    {
        var file = BanFile.Read(SampleFiles.Ban);

        Assert.Equal(16, file.NumColumns);
        Assert.Equal(16, file.Banners.Count);
        Assert.Contains("Library of Congress", file.Title);
        Assert.Contains("Banner 1 - Demographics", file.Title);

        var first = file.Banners[0];
        Assert.Equal("Total", first.CtLabel);
        Assert.Equal("ALL", first.BCriteria);
    }

    [Fact]
    public void WriteThenRead_RoundTripsExactly()
    {
        var original = BanFile.Read(SampleFiles.Ban);

        var tempPath = Path.Combine(Path.GetTempPath(), $"roundtrip_{Guid.NewGuid():N}.ban");
        try
        {
            BanFile.Write(tempPath, original);
            var roundTrippedBytes = File.ReadAllBytes(tempPath);
            var originalBytes = File.ReadAllBytes(SampleFiles.Ban);
            Assert.Equal(originalBytes, roundTrippedBytes);
        }
        finally
        {
            File.Delete(tempPath);
        }
    }
}
