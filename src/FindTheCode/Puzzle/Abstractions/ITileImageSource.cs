using FindTheCode.Puzzle.Models;

namespace FindTheCode.Puzzle.Abstractions;

/// <summary>Reads the pixels of a tile (e.g. a PNG on disk).</summary>
internal interface ITileImageSource
{
    Task<TileImage> LoadAsync(int tileNumber, CancellationToken cancellationToken);
}
