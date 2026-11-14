using FindTheCode.Download;
using FindTheCode.Download.Infrastructure;
using FindTheCode.Download.Models;

// Composition root: the only place that knows the concrete implementations.
var options = new DownloadOptions
{
    ContainerUri = new Uri("https://inversionrecruitment.blob.core.windows.net/find-the-code/"),
    TileCount = 1200,
    OutputDirectory = args.Length > 0 ? args[0] : "tiles",
};

using var cts = new CancellationTokenSource();
ConsoleCancelEventHandler onCancelKey = (_, e) =>
{
    e.Cancel = true;            // let the downloader stop cleanly instead of killing the process
    cts.Cancel();
};
Console.CancelKeyPress += onCancelKey;

try
{
    using var httpClient = new HttpClient(new RetryHandler { InnerHandler = new SocketsHttpHandler() })
    {
        Timeout = TimeSpan.FromSeconds(60),   // overall limit per tile, including retries
    };

    var store = new FileSystemTileStore(options.OutputDirectory);
    var downloader = new TileDownloader(new BlobTileSource(httpClient, options.ContainerUri), store);

    Console.WriteLine($"Downloading {options.TileCount} tiles to {store.DirectoryPath}");

    var result = await downloader.DownloadAllAsync(options, new ConsoleDownloadProgress(Console.Out), cts.Token);

    Console.WriteLine($"Downloaded: {result.Downloaded}, already cached: {result.AlreadyCached}, failed: {result.Failures.Count}");
    foreach (var failure in result.Failures)
        Console.WriteLine($"  Tile {failure.TileNumber}: {failure.Reason}");

    return result.IsComplete ? 0 : 1;
}
catch (OperationCanceledException) when (cts.IsCancellationRequested)
{
    Console.WriteLine("Cancelled. Run again to resume; cached tiles are skipped.");
    return 2;
}
finally
{
    Console.CancelKeyPress -= onCancelKey;   // before cts is disposed, so a late Ctrl+C can't hit a disposed source
}
