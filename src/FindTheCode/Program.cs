using FindTheCode.Download;
using FindTheCode.Download.Infrastructure;
using FindTheCode.Download.Models;
using FindTheCode.Puzzle;
using FindTheCode.Puzzle.Infrastructure;
using FindTheCode.Puzzle.Matching;
using FindTheCode.Puzzle.Models;

// Composition root: the only place that knows the concrete implementations.
// Usage: FindTheCode [tilesDirectory] [--compare-metrics]
var compareMetrics = args.Contains("--compare-metrics", StringComparer.OrdinalIgnoreCase);
var tilesDirectory = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal)) ?? "tiles";

var grid = new GridSize(columns: 40, rows: 30);
var options = new DownloadOptions
{
    ContainerUri = new Uri("https://inversionrecruitment.blob.core.windows.net/find-the-code/"),
    TileCount = grid.TileCount,
    OutputDirectory = tilesDirectory,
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

    var store = new FileSystemTileStore(options.OutputDirectory);
    var downloader = new TileDownloader(new BlobTileSource(httpClient, options.ContainerUri), store);

    Console.WriteLine($"Downloading {options.TileCount} tiles to {store.DirectoryPath}");
    var download = await downloader.DownloadAllAsync(options, new ConsoleDownloadProgress(Console.Out), cts.Token);

    Console.WriteLine($"Downloaded: {download.Downloaded}, already cached: {download.AlreadyCached}, failed: {download.Failures.Count}");
    foreach (var failure in download.Failures)
        Console.WriteLine($"  Tile {failure.TileNumber}: {failure.Reason}");
    if (!download.IsComplete)
        return 1;

    // Step 3: load, extract edges, classify by black border.
    var loader = new TileLoader(new PngTileImageSource(store.DirectoryPath), new TileAnalyzer());
    var tileSet = await loader.LoadAsync(grid, cancellationToken: cts.Token);

    Console.WriteLine($"Loaded {tileSet.Tiles.Count} tiles into a {grid.Columns}x{grid.Rows} grid:");
    foreach (var role in Enum.GetValues<TileRole>().Where(r => r != TileRole.Invalid))
        Console.WriteLine($"  {role,-18} {tileSet.WithRole(role).Count}");
    Console.WriteLine($"Corners: top-left {tileSet.TopLeft.Number}, top-right {tileSet.TopRight.Number}, " +
                      $"bottom-left {tileSet.BottomLeft.Number}, bottom-right {tileSet.BottomRight.Number}");

    // Step 4: edge compatibility with the chosen metric (docs/step-4-edge-matching.md).
    // --compare-metrics also runs the baseline, to re-check that decision.
    IEdgeMetric[] metrics = compareMetrics
        ? [new ColourDifferenceMetric(), new GradientPredictionMetric()]
        : [new GradientPredictionMetric()];

    Console.WriteLine("Edge matching (best buddies = mutual best matches; ratio = best / second-best cost, lower is clearer):");
    foreach (var metric in metrics)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var compatibility = EdgeCompatibility.Build(tileSet, metric, cts.Token);
        var quality = MatchQualityAnalyzer.Measure(tileSet, compatibility);
        stopwatch.Stop();

        Console.WriteLine($"  {metric.Name} ({stopwatch.Elapsed.TotalSeconds:F1}s)");
        foreach (var q in quality)
            Console.WriteLine($"    {q.Direction,-10} best buddies {q.BestBuddies}/{q.TruePairs} ({q.BestBuddyShare:P1}), median ratio {q.MedianRatio:F3}, 90th pct {q.P90Ratio:F3}");
    }

    return 0;
}
catch (OperationCanceledException) when (cts.IsCancellationRequested)
{
    Console.WriteLine("Cancelled. Run again to resume; cached tiles are skipped.");
    return 2;
}
catch (PuzzleDataException ex)
{
    Console.WriteLine($"Invalid tile data: {ex.Message}");
    return 3;
}
finally
{
    Console.CancelKeyPress -= onCancelKey;   // before cts is disposed, so a late Ctrl+C can't hit a disposed source
}
