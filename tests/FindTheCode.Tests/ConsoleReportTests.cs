using FindTheCode.Download.Models;
using FindTheCode.Puzzle;
using FindTheCode.Puzzle.Matching;
using FindTheCode.Puzzle.Models;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests;

public class ConsoleReportTests
{
    private static async Task<PuzzleRunResult> SolvedAsync(bool compareMetrics = false)
    {
        var grid = new GridSize(5, 4);
        var (images, _) = SyntheticPuzzle.Images(grid, tileSize: 6, SyntheticPuzzle.WavePicture, shuffleSeed: 41);
        var pipeline = new PuzzlePipeline(
            new TileLoader(new FakeTileImageSource(images), new TileAnalyzer()),
            new GradientPredictionMetric(),
            compareMetrics ? [new ColourDifferenceMetric()] : []);
        return await pipeline.RunAsync(grid);
    }

    [Fact]
    public void Download_ListsEveryFailure()
    {
        using var output = new StringWriter();

        new ConsoleReport(output).Download(new DownloadResult(10, 5, [new TileFailure(3, "timed out"), new TileFailure(9, "404")]));

        var text = output.ToString();
        Assert.Contains("Downloaded: 10, already cached: 5, failed: 2", text);
        Assert.Contains("Tile 3: timed out", text);
        Assert.Contains("Tile 9: 404", text);
    }

    [Fact]
    public async Task Run_PrintsTilesMetricsAndSolution()
    {
        using var output = new StringWriter();

        new ConsoleReport(output).Run(await SolvedAsync(compareMetrics: true));

        var text = output.ToString();
        Assert.Contains("Loaded 20 tiles into a 5x4 grid", text);
        Assert.Contains("Interior           6", text);
        Assert.Contains("colour difference", text);
        Assert.Contains("gradient prediction", text);
        Assert.Contains("seams are mutual best matches", text);
        Assert.Contains("Neighbour rank among candidates", text);
    }

    [Fact]
    public async Task Saved_PrintsBothPathsAndImageSize()
    {
        using var output = new StringWriter();

        new ConsoleReport(output).Saved(await SolvedAsync(), [@"out\a.csv", @"out\s.png"]);

        Assert.Contains(@"Arrangement saved to out\a.csv", output.ToString());
        Assert.Contains(@"Image (30x24) saved to out\s.png", output.ToString());
    }
}
