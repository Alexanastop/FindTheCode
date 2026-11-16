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
/// <remarks>
/// Only failures that are about the file become <see cref="CorruptTileException"/> (which the app
/// repairs by downloading the tile again): disk errors, and anything the decoder throws for bad
/// data. Exceptions from this class's own code are bugs and are not disguised as bad tiles.
/// </remarks>
internal sealed class PngTileImageSource(string directory) : ITileImageSource
{
    private readonly string _directory = Path.GetFullPath(directory);

    public async Task<TileImage> LoadAsync(int tileNumber, CancellationToken cancellationToken)
    {
        var path = Path.Combine(_directory, TileFileName.For(tileNumber));

        byte[] bytes;
        try
        {
            bytes = await File.ReadAllBytesAsync(path, cancellationToken);   // async I/O; decoding is CPU-bound
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw Corrupt(tileNumber, path, ex.Message, ex);
        }

        ImageResult decoded;
        try
        {
            decoded = ImageResult.FromMemory(bytes, ColorComponents.RedGreenBlue);   // 3 bytes per pixel, row-major
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Third-party boundary: StbImageSharp reports bad data with plain exceptions.
            throw Corrupt(tileNumber, path, ex.Message, ex);
        }

        if (decoded.Width < 2 || decoded.Height < 2)
            throw Corrupt(tileNumber, path, $"the image is {decoded.Width}x{decoded.Height}, too small to have edges", null);

        var pixels = ImmutableArray.CreateBuilder<Rgb>(decoded.Width * decoded.Height);
        for (var i = 0; i < decoded.Data.Length; i += 3)
            pixels.Add(new Rgb(decoded.Data[i], decoded.Data[i + 1], decoded.Data[i + 2]));

        return new TileImage(decoded.Width, decoded.Height, pixels.MoveToImmutable());
    }

    private static CorruptTileException Corrupt(int tileNumber, string path, string reason, Exception? cause) =>
        new(tileNumber, $"Tile {tileNumber} can't be read from {path}: {reason.TrimEnd('.')}.", cause);
}
