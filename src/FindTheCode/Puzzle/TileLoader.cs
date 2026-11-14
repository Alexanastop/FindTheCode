using FindTheCode.Puzzle.Abstractions;
using FindTheCode.Puzzle.Models;

namespace FindTheCode.Puzzle;

/// <summary>Loads and analyses every tile of the grid and returns a validated <see cref="TileSet"/>.</summary>
internal sealed class TileLoader(ITileImageSource source, TileAnalyzer analyzer)
{
    /// <param name="maxParallelism">Defaults to the processor count: decoding PNGs is CPU-bound.</param>
    public async Task<TileSet> LoadAsync(GridSize grid, int? maxParallelism = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(grid);
        var parallelism = maxParallelism ?? Environment.ProcessorCount;
        ArgumentOutOfRangeException.ThrowIfLessThan(parallelism, 1, nameof(maxParallelism));

        var tiles = new Tile[grid.TileCount];   // each iteration writes its own slot: no locking needed

        await Parallel.ForEachAsync(
            Enumerable.Range(1, grid.TileCount),
            new ParallelOptions { MaxDegreeOfParallelism = parallelism, CancellationToken = cancellationToken },
            async (number, ct) =>
            {
                var image = await source.LoadAsync(number, ct);
                tiles[number - 1] = analyzer.Analyze(number, image);
            });

        return TileSet.Create(grid, tiles);
    }
}
