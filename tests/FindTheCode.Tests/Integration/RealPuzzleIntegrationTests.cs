using FindTheCode.Download;
using FindTheCode.Download.Infrastructure;
using FindTheCode.Download.Models;
using FindTheCode.Puzzle;
using FindTheCode.Puzzle.Infrastructure;
using FindTheCode.Puzzle.Matching;
using FindTheCode.Puzzle.Models;

namespace FindTheCode.Tests.Integration;

/// <summary>
/// Regression test on the real puzzle: downloads the 1200 tiles (cached in %TEMP% between runs),
/// solves, and compares with the arrangement verified by eye (the image shows the number 105).
/// Runs in the Integration workflow (PRs to main, weekly, on demand), not in the per-push CI.
/// </summary>
[Trait("Category", "Integration")]
public class RealPuzzleIntegrationTests(ITestOutputHelper output)
{
    private static readonly GridSize Grid = new(columns: 40, rows: 30);
    private static readonly string TilesCache = Path.Combine(Path.GetTempPath(), "FindTheCode-tiles");

    private static async Task<PuzzleRunResult> SolveRealPuzzleAsync()
    {
        using var httpClient = new HttpClient(new RetryHandler { InnerHandler = new SocketsHttpHandler() });
        var options = new DownloadOptions
        {
            ContainerUri = new Uri("https://inversionrecruitment.blob.core.windows.net/find-the-code/"),
            TileCount = Grid.TileCount,
            OutputDirectory = TilesCache,
        };
        var download = await new TileDownloader(new BlobTileSource(httpClient, options.ContainerUri), new FileSystemTileStore(TilesCache))
            .DownloadAllAsync(options);
        Assert.True(download.IsComplete, $"{download.Failures.Count} tiles failed to download");

        var pipeline = new PuzzlePipeline(
            new TileLoader(new PngTileImageSource(TilesCache), new TileAnalyzer()), new GradientPredictionMetric(), []);
        return await pipeline.RunAsync(Grid);
    }

    private static Dictionary<GridPosition, int> ExpectedArrangement()
    {
        using var reader = File.OpenText(Path.Combine(AppContext.BaseDirectory, "Integration", "expected-arrangement.csv"));
        return ArrangementCsv.Read(reader);
    }

    [Fact]
    public async Task Solve_RealTiles_MatchesTheVerifiedArrangement()
    {
        var result = await SolveRealPuzzleAsync();
        var expected = ExpectedArrangement();

        var wrong = expected.Where(kv => result.Solution.TileAt(kv.Key) != kv.Value).Select(kv => kv.Key).ToList();
        Assert.True(wrong.Count == 0, $"{wrong.Count} tiles differ from the verified arrangement, e.g. at {string.Join(", ", wrong.Take(5))}");
    }

    [Fact]
    public async Task BestBuddies_OnRealTiles_AreAlmostAlwaysTrueNeighbours()
    {
        // Step 4 assumed mutual best matches are almost always right; check it against the answer.
        var result = await SolveRealPuzzleAsync();
        var expected = ExpectedArrangement();
        var position = expected.ToDictionary(kv => kv.Value, kv => kv.Key);
        var compatibility = result.Compatibility;

        int buddies = 0, correct = 0;
        foreach (var a in Enumerable.Range(1, compatibility.Count))
        {
            var right = compatibility.RightPartnersOf(a).Best;
            if (right != 0 && compatibility.LeftPartnersOf(right).Best == a)
            {
                buddies++;
                if (position[a].Right == position[right])
                    correct++;
            }

            var below = compatibility.BelowPartnersOf(a).Best;
            if (below != 0 && compatibility.AbovePartnersOf(below).Best == a)
            {
                buddies++;
                if (position[a].Below == position[below])
                    correct++;
            }
        }

        var precision = (double)correct / buddies;
        output.WriteLine($"Best buddies: {buddies}, true neighbours: {correct} ({precision:P2})");
        Assert.True(precision >= 0.99, $"Only {precision:P2} of {buddies} best buddies are true neighbours.");
    }
}
