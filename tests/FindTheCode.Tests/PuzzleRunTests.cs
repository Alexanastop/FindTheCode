using FindTheCode.Download;
using FindTheCode.Download.Models;
using FindTheCode.Puzzle;
using FindTheCode.Puzzle.Abstractions;
using FindTheCode.Puzzle.Matching;
using FindTheCode.Puzzle.Models;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests;

public class PuzzleRunTests
{
    private static readonly GridSize Grid = new(columns: 5, rows: 4);

    /// <summary>Reports chosen tiles as corrupt until the store has removed (and so re-downloaded) them.</summary>
    private sealed class CorruptUntilRepaired(ITileImageSource inner, InMemoryTileStore store, int corruptTile, bool everRepairable = true)
        : ITileImageSource
    {
        public Task<TileImage> LoadAsync(int tileNumber, CancellationToken cancellationToken) =>
            tileNumber == corruptTile && !(everRepairable && store.Removed.Contains(tileNumber))
                ? Task.FromException<TileImage>(new CorruptTileException(tileNumber, $"Tile {tileNumber} can't be read: bad data."))
                : inner.LoadAsync(tileNumber, cancellationToken);
    }

    private static (PuzzleRun Run, FakeTileSource Source, InMemoryTileStore Store, StringWriter Log) Create(
        Func<InMemoryTileStore, ITileImageSource> imageSource, params int[] failingDownloads)
    {
        var source = new FakeTileSource(failingDownloads);
        var store = new InMemoryTileStore();
        var options = new DownloadOptions { ContainerUri = new Uri("https://example.test/c/"), TileCount = Grid.TileCount, OutputDirectory = "unused" };
        var pipeline = new PuzzlePipeline(new TileLoader(imageSource(store), new TileAnalyzer()), new GradientPredictionMetric(), []);
        var log = new StringWriter();
        return (new PuzzleRun(new TileDownloader(source, store), store, options, pipeline, Grid, progress: null, log), source, store, log);
    }

    private static FakeTileImageSource Images() =>
        new(SyntheticPuzzle.Images(Grid, tileSize: 6, SyntheticPuzzle.WavePicture, shuffleSeed: 40).Images);

    [Fact]
    public async Task RunAsync_AllGood_DownloadsAndSolves()
    {
        var (sut, _, store, log) = Create(_ => Images());

        var outcome = await sut.RunAsync();

        Assert.True(outcome.Download.IsComplete);
        Assert.NotNull(outcome.Result);
        Assert.Empty(store.Removed);
        Assert.Equal("", log.ToString());
    }

    [Fact]
    public async Task RunAsync_CorruptCachedTile_IsDownloadedAgainAndTheRunSucceeds()
    {
        var (sut, source, store, log) = Create(s => new CorruptUntilRepaired(Images(), s, corruptTile: 7));

        var outcome = await sut.RunAsync();

        Assert.NotNull(outcome.Result);
        Assert.Equal([7], store.Removed);
        Assert.Equal(2, source.Requested.Count(t => t == 7));   // first download + repair
        Assert.Contains("Downloading tile 7 again", log.ToString());
    }

    [Fact]
    public async Task RunAsync_TileStillCorruptAfterRepair_Throws()
    {
        // Broken at the source: re-downloading doesn't help, so the error must surface, not loop.
        var (sut, _, store, _) = Create(s => new CorruptUntilRepaired(Images(), s, corruptTile: 7, everRepairable: false));

        var ex = await Assert.ThrowsAsync<CorruptTileException>(() => sut.RunAsync());

        Assert.Equal(7, ex.TileNumber);
        Assert.Equal([7], store.Removed);   // repaired once, not forever
    }

    [Fact]
    public async Task RunAsync_DownloadIncomplete_DoesNotSolve()
    {
        var (sut, _, _, _) = Create(_ => Images(), failingDownloads: 3);

        var outcome = await sut.RunAsync();

        Assert.False(outcome.Download.IsComplete);
        Assert.Null(outcome.Result);
    }
}
