using FindTheCode.Download;
using FindTheCode.Download.Abstractions;
using FindTheCode.Download.Infrastructure;
using FindTheCode.Download.Models;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests.Download;

public class TileDownloaderTests
{
    private static DownloadOptions Options(int tileCount, int maxParallelism = 4) => new()
    {
        ContainerUri = new Uri("https://example.test/container/"),
        TileCount = tileCount,
        OutputDirectory = "unused",
        MaxParallelism = maxParallelism,
    };

    [Fact]
    public async Task DownloadAllAsync_EmptyStore_DownloadsAndSavesEveryTile()
    {
        var source = new FakeTileSource();
        var store = new InMemoryTileStore();
        var sut = new TileDownloader(source, store);

        var result = await sut.DownloadAllAsync(Options(tileCount: 20));

        Assert.True(result.IsComplete);
        Assert.Equal(20, result.Downloaded);
        Assert.Equal(0, result.AlreadyCached);
        Assert.Equal(Enumerable.Range(1, 20), store.Tiles.Keys.Order());
        Assert.Equal(TestData.PngFor(7), store.Tiles[7]);
    }

    [Fact]
    public async Task DownloadAllAsync_SomeTilesCached_SkipsThemWithoutCallingTheSource()
    {
        var source = new FakeTileSource();
        var store = new InMemoryTileStore();
        store.Tiles[2] = [1];
        store.Tiles[5] = [1];
        var sut = new TileDownloader(source, store);

        var result = await sut.DownloadAllAsync(Options(tileCount: 6));

        Assert.Equal(4, result.Downloaded);
        Assert.Equal(2, result.AlreadyCached);
        Assert.DoesNotContain(2, source.Requested);
        Assert.DoesNotContain(5, source.Requested);
    }

    [Fact]
    public async Task DownloadAllAsync_SomeTilesFail_ContinuesAndReportsFailuresInOrder()
    {
        var source = new FakeTileSource(failingTiles: [9, 3]);
        var store = new InMemoryTileStore();
        var sut = new TileDownloader(source, store);

        var result = await sut.DownloadAllAsync(Options(tileCount: 10));

        Assert.False(result.IsComplete);
        Assert.Equal(8, result.Downloaded);
        Assert.Equal([3, 9], result.Failures.Select(f => f.TileNumber));
        Assert.All(result.Failures, f => Assert.Contains("Simulated failure", f.Reason));
        Assert.False(store.Contains(3));
        Assert.False(store.Contains(9));
    }

    [Fact]
    public async Task DownloadAllAsync_TileTimesOut_RecordsFailureAndContinues()
    {
        // An HTTP timeout surfaces as TaskCanceledException; it must not be mistaken for a user cancellation.
        var source = new FakeTileSource { TimingOutTiles = new HashSet<int> { 5 } };
        var store = new InMemoryTileStore();
        var sut = new TileDownloader(source, store);

        var result = await sut.DownloadAllAsync(Options(tileCount: 10));

        Assert.Equal(9, result.Downloaded);
        var failure = Assert.Single(result.Failures);
        Assert.Equal(5, failure.TileNumber);
        Assert.Contains("timed out", failure.Reason);
    }

    [Fact]
    public async Task DownloadAllAsync_ReportsProgressForEveryTileUpToTotal()
    {
        var progress = new RecordingProgress<DownloadProgress>();
        var sut = new TileDownloader(new FakeTileSource(failingTiles: [4]), new InMemoryTileStore());

        await sut.DownloadAllAsync(Options(tileCount: 12), progress);

        Assert.Equal(12, progress.Reports.Count);
        Assert.Equal(Enumerable.Range(1, 12), progress.Reports.Select(p => p.Completed).Order());
        Assert.All(progress.Reports, p => Assert.Equal(12, p.Total));
    }

    [Fact]
    public async Task DownloadAllAsync_NeverExceedsMaxParallelism()
    {
        var source = new FakeTileSource { Delay = TimeSpan.FromMilliseconds(20) };
        var sut = new TileDownloader(source, new InMemoryTileStore());

        await sut.DownloadAllAsync(Options(tileCount: 30, maxParallelism: 3));

        Assert.InRange(source.MaxConcurrentRequests, 1, 3);
    }

    [Fact]
    public async Task DownloadAllAsync_Cancelled_ThrowsOperationCanceledException()
    {
        var source = new FakeTileSource { Delay = TimeSpan.FromSeconds(5) };
        var sut = new TileDownloader(source, new InMemoryTileStore());
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => sut.DownloadAllAsync(Options(tileCount: 100), cancellationToken: cts.Token));
    }
}
