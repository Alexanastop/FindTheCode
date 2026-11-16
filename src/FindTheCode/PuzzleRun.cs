using FindTheCode.Download;
using FindTheCode.Download.Abstractions;
using FindTheCode.Download.Models;
using FindTheCode.Puzzle;
using FindTheCode.Puzzle.Models;

namespace FindTheCode;

/// <summary>What a run produced: the download summary, and the solved puzzle if the download completed.</summary>
internal sealed record PuzzleRunOutcome(DownloadResult Download, PuzzleRunResult? Result);

/// <summary>
/// Steps 1–6 end to end, with self-repair of the tile cache: if a cached tile turns out to be
/// missing or corrupt, it is removed, downloaded again, and the run retried. Each tile is repaired
/// at most once, so a tile that is broken at the source still fails with a clear message.
/// </summary>
internal sealed class PuzzleRun(
    TileDownloader downloader,
    ITileStore store,
    DownloadOptions downloadOptions,
    PuzzlePipeline pipeline,
    GridSize grid,
    IProgress<DownloadProgress>? progress,
    TextWriter log)
{
    public async Task<PuzzleRunOutcome> RunAsync(CancellationToken cancellationToken = default)
    {
        var repaired = new HashSet<int>();
        while (true)
        {
            var download = await downloader.DownloadAllAsync(downloadOptions, progress, cancellationToken);
            if (!download.IsComplete)
                return new PuzzleRunOutcome(download, null);

            try
            {
                return new PuzzleRunOutcome(download, await pipeline.RunAsync(grid, cancellationToken));
            }
            catch (CorruptTileException ex) when (repaired.Add(ex.TileNumber))
            {
                log.WriteLine($"{ex.Message} Downloading tile {ex.TileNumber} again.");
                store.Remove(ex.TileNumber);
            }
        }
    }
}
