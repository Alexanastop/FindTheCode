using System.Collections.Immutable;
using FindTheCode.Common;
using FindTheCode.Puzzle.Abstractions;
using FindTheCode.Puzzle.Models;
using StbImageSharp;

namespace FindTheCode.Puzzle.Infrastructure;

/// <summary>
/// Reads tile PNGs from a folder. The only class that knows the imaging library (StbImageSharp:
/// public domain, fully managed, no native dependencies, no licence key).
/// </summary>
internal sealed class PngTileImageSource(string directory) : ITileImageSource
{
    private readonly string _directory = Path.GetFullPath(directory);

    public async Task<TileImage> LoadAsync(int tileNumber, CancellationToken cancellationToken)
    {
        var path = Path.Combine(_directory, TileFileName.For(tileNumber));
        var bytes = await File.ReadAllBytesAsync(path, cancellationToken);   // async I/O; decoding is CPU-bound

        var decoded = ImageResult.FromMemory(bytes, ColorComponents.RedGreenBlue);   // 3 bytes per pixel, row-major

        var pixels = ImmutableArray.CreateBuilder<Rgb>(decoded.Width * decoded.Height);
        for (var i = 0; i < decoded.Data.Length; i += 3)
            pixels.Add(new Rgb(decoded.Data[i], decoded.Data[i + 1], decoded.Data[i + 2]));

        return new TileImage(decoded.Width, decoded.Height, pixels.MoveToImmutable());
    }
}
