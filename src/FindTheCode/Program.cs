using FindTheCode;
using FindTheCode.Download;
using FindTheCode.Download.Infrastructure;
using FindTheCode.Download.Models;
using FindTheCode.Puzzle;
using FindTheCode.Puzzle.Infrastructure;
using FindTheCode.Puzzle.Matching;
using FindTheCode.Puzzle.Models;
using FindTheCode.Puzzle.Solving;

// Composition root: wiring, arguments and console output only. The work happens in
// TileDownloader (step 1) and PuzzlePipeline (steps 3-5).
CommandLineOptions options;
try
{
    options = CommandLineOptions.Parse(args);
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine(ex.Message);
    Console.Error.WriteLine(CommandLineOptions.Usage);
    return (int)ExitCode.InvalidArguments;
}

var grid = new GridSize(columns: 40, rows: 30);
var downloadOptions = new DownloadOptions
{
    ContainerUri = new Uri("https://inversionrecruitment.blob.core.windows.net/find-the-code/"),
    TileCount = grid.TileCount,
    OutputDirectory = options.TilesDirectory,
};

using var cts = new CancellationTokenSource();
ConsoleCancelEventHandler onCancelKey = (_, e) =>
{
    e.Cancel = true;            // let the app stop cleanly instead of killing the process
    cts.Cancel();
};
Console.CancelKeyPress += onCancelKey;

try
{
    // Step 1: download (skips tiles already on disk).
    using var httpClient = new HttpClient(new RetryHandler { InnerHandler = new SocketsHttpHandler() })
    {
        Timeout = TimeSpan.FromSeconds(60),   // overall limit per tile, including retries
    };

    var store = new FileSystemTileStore(downloadOptions.OutputDirectory);
    var downloader = new TileDownloader(new BlobTileSource(httpClient, downloadOptions.ContainerUri), store);

    Console.WriteLine($"Downloading {downloadOptions.TileCount} tiles to {store.DirectoryPath}");
    var download = await downloader.DownloadAllAsync(downloadOptions, new ConsoleDownloadProgress(Console.Out), cts.Token);
    Console.WriteLine($"Downloaded: {download.Downloaded}, already cached: {download.AlreadyCached}, failed: {download.Failures.Count}");
    foreach (var failure in download.Failures)
        Console.WriteLine($"  Tile {failure.TileNumber}: {failure.Reason}");
    if (!download.IsComplete)
        return (int)ExitCode.DownloadIncomplete;

    // Steps 3-5: load and classify, match edges, solve.
    var pipeline = new PuzzlePipeline(
        new TileLoader(new PngTileImageSource(store.DirectoryPath), new TileAnalyzer()),
        new GradientPredictionMetric(),
        options.CompareMetrics ? [new ColourDifferenceMetric()] : []);
    var result = await pipeline.RunAsync(grid, cts.Token);

    PrintTiles(result.TileSet);
    PrintMetrics(result.MetricEvaluations);
    PrintSolution(result);

    var outputPath = Path.GetFullPath(options.OutputPath);
    await using (var writer = new StreamWriter(outputPath))
        ArrangementCsv.Write(result.Solution, writer);
    Console.WriteLine($"Arrangement saved to {outputPath}");

    return (int)ExitCode.Success;
}
catch (OperationCanceledException) when (cts.IsCancellationRequested)
{
    Console.WriteLine("Cancelled. Run again to resume; cached tiles are skipped.");
    return (int)ExitCode.Cancelled;
}
catch (PuzzleDataException ex)
{
    Console.WriteLine($"Invalid tile data: {ex.Message}");
    return (int)ExitCode.InvalidTiles;
}
catch (PuzzleUnsolvableException ex)
{
    Console.WriteLine($"Not solved: {ex.Message}");
    return (int)ExitCode.Unsolvable;
}
finally
{
    Console.CancelKeyPress -= onCancelKey;   // before cts is disposed, so a late Ctrl+C can't hit a disposed source
}

static void PrintTiles(TileSet tileSet)
{
    Console.WriteLine($"Loaded {tileSet.Tiles.Count} tiles into a {tileSet.Grid.Columns}x{tileSet.Grid.Rows} grid:");
    foreach (var role in Enum.GetValues<TileRole>().Where(r => r != TileRole.Invalid))
        Console.WriteLine($"  {role,-18} {tileSet.WithRole(role).Count}");
    Console.WriteLine($"Corners: top-left {tileSet.TopLeft.Number}, top-right {tileSet.TopRight.Number}, " +
                      $"bottom-left {tileSet.BottomLeft.Number}, bottom-right {tileSet.BottomRight.Number}");
}

static void PrintMetrics(IReadOnlyList<MetricEvaluation> evaluations)
{
    Console.WriteLine("Edge matching (best buddies = mutual best matches; ratio = best / second-best cost, lower is clearer):");
    foreach (var evaluation in evaluations)
    {
        Console.WriteLine($"  {evaluation.MetricName} ({evaluation.Elapsed.TotalSeconds:F1}s)");
        foreach (var q in evaluation.Quality)
            Console.WriteLine($"    {q.Direction,-10} best buddies {q.BestBuddies}/{q.TruePairs} ({q.BestBuddyShare:P1}), median ratio {q.MedianRatio:F3}, 90th pct {q.P90Ratio:F3}");
    }
}

static void PrintSolution(PuzzleRunResult result)
{
    var report = result.Report;
    Console.WriteLine($"Solved in {result.SolveTime.TotalSeconds:F1}s: {report.BestBuddySeams}/{report.Seams} seams are mutual best matches " +
                      $"({report.BestBuddyShare:P1}), total cost {report.TotalCost:N0}.");
    Console.WriteLine($"  Neighbour rank among candidates: 1st {report.ShareWithinRank(1):P1}, top 3 {report.ShareWithinRank(3):P1}, " +
                      $"top {PuzzleSolver.DefaultCandidatesPerSide} {report.ShareWithinRank(PuzzleSolver.DefaultCandidatesPerSide):P1}, worst {report.WorstRank}.");
    Console.WriteLine("  Most expensive seams (where mistakes usually are):");
    foreach (var seam in report.WorstSeams.Take(5))
        Console.WriteLine($"    {seam.FirstTile} {(seam.Horizontal ? "->" : "v ")} {seam.SecondTile} at {seam.First}: cost {seam.Cost:N0}, rank {seam.Rank}{(seam.IsBestBuddy ? "" : "  (not a best buddy)")}");
}
