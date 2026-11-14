using FindTheCode.Puzzle;
using FindTheCode.Puzzle.Models;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests.Puzzle;

public class TileLoaderTests
{
    [Fact]
    public async Task LoadAsync_LoadsAnalysesAndValidatesEveryTile()
    {
        var grid = new GridSize(columns: 5, rows: 4);
        var sut = new TileLoader(new FakeTileImageSource(TileImages.ForGrid(grid)), new TileAnalyzer());

        var set = await sut.LoadAsync(grid, maxParallelism: 3);

        Assert.Equal(20, set.Tiles.Count);
        Assert.Equal(Enumerable.Range(1, 20), set.Tiles.Select(t => t.Number));
        Assert.Equal(20, set.BottomRight.Number);
        Assert.Equal(6, set.WithRole(TileRole.Interior).Count);
    }

    [Fact]
    public async Task LoadAsync_SourceFails_Propagates()
    {
        var grid = new GridSize(3, 3);
        var images = TileImages.ForGrid(grid);
        images.Remove(5);
        var sut = new TileLoader(new FakeTileImageSource(images), new TileAnalyzer());

        await Assert.ThrowsAsync<FileNotFoundException>(() => sut.LoadAsync(grid));
    }

    [Fact]
    public async Task LoadAsync_TilesDontFitGrid_ThrowsPuzzleDataException()
    {
        // 12 tiles bordered for a 4x3 grid, read as a 6x2 grid (same count, different shape):
        // the role counts can't match, so the set is rejected.
        var images = TileImages.ForGrid(new GridSize(4, 3));
        var sut = new TileLoader(new FakeTileImageSource(images), new TileAnalyzer());

        var ex = await Assert.ThrowsAsync<PuzzleDataException>(() => sut.LoadAsync(new GridSize(6, 2)));

        Assert.Contains("Tiles don't fit a 6x2 grid", ex.Message);
    }

    [Fact]
    public async Task LoadAsync_DefaultParallelism_LoadsEverything()
    {
        var grid = new GridSize(4, 3);
        var sut = new TileLoader(new FakeTileImageSource(TileImages.ForGrid(grid)), new TileAnalyzer());

        var set = await sut.LoadAsync(grid);   // maxParallelism = processor count

        Assert.Equal(12, set.Tiles.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]   // -1 would mean "unbounded" to Parallel.ForEachAsync
    public async Task LoadAsync_NonPositiveParallelism_Throws(int maxParallelism)
    {
        var grid = new GridSize(2, 2);
        var sut = new TileLoader(new FakeTileImageSource(TileImages.ForGrid(grid)), new TileAnalyzer());

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => sut.LoadAsync(grid, maxParallelism));
    }

    [Fact]
    public async Task LoadAsync_Cancelled_Throws()
    {
        var grid = new GridSize(3, 3);
        var sut = new TileLoader(new FakeTileImageSource(TileImages.ForGrid(grid)), new TileAnalyzer());
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sut.LoadAsync(grid, cancellationToken: cts.Token));
    }
}
