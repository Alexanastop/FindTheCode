using FindTheCode.Download.Models;

namespace FindTheCode.Tests.Download.Models;

public class DownloadOptionsTests
{
    private static readonly Uri Container = new("https://example.test/c/");

    [Fact]
    public void ValidValues_AreAccepted_AndParallelismDefaultsTo8()
    {
        var options = new DownloadOptions { ContainerUri = Container, TileCount = 1200, OutputDirectory = "tiles" };

        Assert.Equal(1200, options.TileCount);
        Assert.Equal(8, options.MaxParallelism);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveTileCount_Throws(int tileCount) =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new DownloadOptions { ContainerUri = Container, TileCount = tileCount, OutputDirectory = "tiles" });

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]   // -1 would silently mean "unbounded" to Parallel.ForEachAsync
    public void NonPositiveMaxParallelism_Throws(int maxParallelism) =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new DownloadOptions { ContainerUri = Container, TileCount = 1, OutputDirectory = "tiles", MaxParallelism = maxParallelism });

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankOutputDirectory_Throws(string directory) =>
        Assert.Throws<ArgumentException>(
            () => new DownloadOptions { ContainerUri = Container, TileCount = 1, OutputDirectory = directory });

    [Fact]
    public void RelativeContainerUri_Throws() =>
        Assert.Throws<ArgumentException>(
            () => new DownloadOptions { ContainerUri = new Uri("container/", UriKind.Relative), TileCount = 1, OutputDirectory = "tiles" });
}
