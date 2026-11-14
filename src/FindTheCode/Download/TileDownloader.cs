using System.Collections.Concurrent;
using FindTheCode.Download.Abstractions;
using FindTheCode.Download.Models;

namespace FindTheCode.Download;

/// <summary>
/// Downloads tiles 1..N in parallel, skipping the ones already in the store.
/// A failed tile doesn't stop the run: failures are collected and reported, and the
/// next run only fetches what is still missing.
/// </summary>
public sealed class TileDownloader(ITileSource source, ITileStore store)
{
    public async Task<DownloadResult> DownloadAllAsync(
        DownloadOptions options,
        IProgress<DownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var failures = new ConcurrentBag<TileFailure>();
        int downloaded = 0, cached = 0, completed = 0;

        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = options.MaxParallelism,
            CancellationToken = cancellationToken,
        };

        await Parallel.ForEachAsync(Enumerable.Range(1, options.TileCount), parallelOptions, async (tileNumber, ct) =>
        {
            try
            {
                if (store.Contains(tileNumber))
                {
                    Interlocked.Increment(ref cached);
                }
                else
                {
                    var content = await source.GetTileAsync(tileNumber, ct);
                    await store.SaveAsync(tileNumber, content, ct);
                    Interlocked.Increment(ref downloaded);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                failures.Add(new TileFailure(tileNumber, ex.Message));
            }
            finally
            {
                progress?.Report(new DownloadProgress(Interlocked.Increment(ref completed), options.TileCount));
            }
        });

        return new DownloadResult(downloaded, cached, [.. failures.OrderBy(f => f.TileNumber)]);
    }
}
