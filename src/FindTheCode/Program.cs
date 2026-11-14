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
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;            // let the downloader stop cleanly instead of killing the process
    cts.Cancel();
};

using var httpClient = new HttpClient(new RetryHandler { InnerHandler = new HttpClientHandler() })
{
    Timeout = TimeSpan.FromSeconds(30),
};

var store = new FileSystemTileStore(options.OutputDirectory);
var downloader = new TileDownloader(new BlobTileSource(httpClient, options.ContainerUri), store);

var progress = new Progress<DownloadProgress>(p =>
{
    if (p.Completed % 100 == 0 || p.Completed == p.Total)
        Console.WriteLine($"  {p.Completed}/{p.Total}");
});

Console.WriteLine($"Downloading {options.TileCount} tiles to {store.DirectoryPath}");

try
{
    var result = await downloader.DownloadAllAsync(options, progress, cts.Token);

    Console.WriteLine($"Downloaded: {result.Downloaded}, already cached: {result.AlreadyCached}, failed: {result.Failures.Count}");
    foreach (var failure in result.Failures)
        Console.WriteLine($"  Tile {failure.TileNumber}: {failure.Reason}");

    return result.IsComplete ? 0 : 1;
}
catch (OperationCanceledException)
{
    Console.WriteLine("Cancelled. Run again to resume; cached tiles are skipped.");
    return 2;
}
