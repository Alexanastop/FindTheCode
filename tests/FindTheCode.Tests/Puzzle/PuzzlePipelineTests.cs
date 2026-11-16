using FindTheCode.Puzzle;
using FindTheCode.Puzzle.Matching;
using FindTheCode.Puzzle.Models;
using FindTheCode.Puzzle.Solving;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests.Puzzle;

public class PuzzlePipelineTests
{
    private static readonly GridSize Grid = new(columns: 8, rows: 6);

    private static (PuzzlePipeline Pipeline, Dictionary<GridPosition, int> Truth) PipelineFor(IReadOnlyList<IEdgeMetric> comparisonMetrics)
    {
        var (images, truth) = SyntheticPuzzle.Images(Grid, tileSize: 6, SyntheticPuzzle.WavePicture, shuffleSeed: 12);
        var loader = new TileLoader(new FakeTileImageSource(images), new TileAnalyzer());
        return (new PuzzlePipeline(loader, new GradientPredictionMetric(), comparisonMetrics), truth);
    }

    [Fact]
    public async Task RunAsync_LoadsMatchesAndSolvesEndToEnd()
    {
        var (sut, truth) = PipelineFor([]);

        var result = await sut.RunAsync(Grid);

        Assert.Equal(48, result.TileSet.Tiles.Count);
        Assert.Equal("gradient prediction", result.Compatibility.MetricName);
        Assert.All(truth, kv => Assert.Equal(kv.Value, result.Solution.TileAt(kv.Key)));
        Assert.Equal(result.Solution.Grid.Columns * (Grid.Rows - 1) + ((Grid.Columns - 1) * Grid.Rows), result.Report.Seams);
        Assert.Equal((48, 36), (result.Image.Width, result.Image.Height));   // 8x6 tiles of 6px
        Assert.Equal(SyntheticPuzzle.WavePicture(10, 10), result.Image[10, 10]);
    }

    [Fact]
    public async Task RunAsync_ComparisonMetrics_AreEvaluatedButNotUsedToSolve()
    {
        var (sut, _) = PipelineFor([new ColourDifferenceMetric()]);

        var result = await sut.RunAsync(Grid);

        Assert.Equal(["colour difference", "gradient prediction"], result.MetricEvaluations.Select(e => e.MetricName));
        Assert.All(result.MetricEvaluations, e => Assert.Equal(2, e.Quality.Count));
        Assert.Equal("gradient prediction", result.Compatibility.MetricName);
    }

    [Fact]
    public async Task RunAsync_InvalidTiles_PropagatesPuzzleDataException()
    {
        var (sut, _) = PipelineFor([]);

        await Assert.ThrowsAsync<PuzzleDataException>(() => sut.RunAsync(new GridSize(6, 8)));   // wrong shape
    }

    [Fact]
    public async Task RunAsync_Cancelled_Throws()
    {
        var (sut, _) = PipelineFor([]);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sut.RunAsync(Grid, cts.Token));
    }
}
