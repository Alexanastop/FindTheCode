using System.Collections.Immutable;

namespace FindTheCode.Puzzle.Models;

/// <summary>Immutable pixels of one tile, row-major, independent of any imaging library.</summary>
internal sealed class TileImage
{
    private readonly ImmutableArray<Rgb> _pixels;

    public TileImage(int width, int height, ImmutableArray<Rgb> pixels)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 2);    // an edge needs an outer and an inner line
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 2);
        if (pixels.Length != width * height)
            throw new ArgumentException($"Expected {width * height} pixels for {width}x{height}, got {pixels.Length}.", nameof(pixels));

        Width = width;
        Height = height;
        _pixels = pixels;
    }

    public int Width { get; }
    public int Height { get; }

    public Rgb this[int x, int y] => _pixels[(y * Width) + x];

    /// <summary>Pixels of row <paramref name="y"/>, left to right.</summary>
    public ImmutableArray<Rgb> Row(int y) => _pixels.Slice(y * Width, Width);

    /// <summary>Pixels of column <paramref name="x"/>, top to bottom.</summary>
    public ImmutableArray<Rgb> Column(int x)
    {
        var column = ImmutableArray.CreateBuilder<Rgb>(Height);
        for (var y = 0; y < Height; y++)
            column.Add(this[x, y]);
        return column.MoveToImmutable();
    }
}
