using FindTheCode;
using FindTheCode.Download;
using FindTheCode.Download.Infrastructure;
using FindTheCode.Download.Models;
using FindTheCode.Puzzle;
using FindTheCode.Puzzle.Infrastructure;
using FindTheCode.Puzzle.Matching;
using FindTheCode.Puzzle.Models;

// Composition root: arguments and wiring only. The work happens in PuzzleRun (steps 1-6),
// the output in ConsoleReport and PuzzleOutput.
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
    using var httpClient = new HttpClient(new RetryHandler { InnerHandler = new SocketsHttpHandler() })
    {
        Timeout = TimeSpan.FromSeconds(60),   // overall limit per tile, including retries
    };

    var store = new FileSystemTileStore(downloadOptions.OutputDirectory);
    var run = new PuzzleRun(
        new TileDownloader(new BlobTileSource(httpClient, downloadOptions.ContainerUri), store),
        store,
        downloadOptions,
        new PuzzlePipeline(
            new TileLoader(new PngTileImageSource(store.DirectoryPath), new TileAnalyzer()),
            new GradientPredictionMetric(),
            options.CompareMetrics ? [new ColourDifferenceMetric()] : []),
        grid,
        new ConsoleDownloadProgress(Console.Out),
        Console.Out);
    var report = new ConsoleReport(Console.Out);

    Console.WriteLine($"Downloading {downloadOptions.TileCount} tiles to {store.DirectoryPath}");
    var outcome = await run.RunAsync(cts.Token);
    report.Download(outcome.Download);
    if (outcome.Result is not { } result)
        return (int)ExitCode.DownloadIncomplete;

    report.Run(result);
    report.Saved(result, await PuzzleOutput.SaveAsync(result, options.OutputPath, options.ImagePath, cts.Token));
    return (int)ExitCode.Success;
}
catch (Exception ex) when (AppFailure.From(ex, cts.IsCancellationRequested) is { } failure)
{
    // Expected failures get a clear message and their own exit code; anything else is a bug and crashes visibly.
    Console.Error.WriteLine(failure.Message);
    return (int)failure.Code;
}
finally
{
    Console.CancelKeyPress -= onCancelKey;   // before cts is disposed, so a late Ctrl+C can't hit a disposed source
}
