using System.Collections.Immutable;
using FindTheCode.Puzzle.Abstractions;
using FindTheCode.Puzzle.Models;

namespace FindTheCode.Tests.TestDoubles;

/// <summary>Builders for synthetic tile images and puzzles.</summary>
internal static class TileImages
{
    public static readonly Rgb Grey = new(128, 128, 128);
    public static readonly Rgb Black = new(0, 0, 0);

    /// <summary>A tile filled with one colour, with the outer line of <paramref name="blackSides"/> painted.</summary>
    public static TileImage Filled(int width, int height, Rgb fill, Side blackSides = Side.None, Rgb? borderColour = null)
    {
        var border = borderColour ?? Black;
        var pixels = new Rgb[width * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var onBorder = (blackSides.HasFlag(Side.Top) && y == 0)
                    || (blackSides.HasFlag(Side.Bottom) && y == height - 1)
                    || (blackSides.HasFlag(Side.Left) && x == 0)
                    || (blackSides.HasFlag(Side.Right) && x == width - 1);
                pixels[(y * width) + x] = onBorder ? border : fill;
            }
        }

        return new TileImage(width, height, [.. pixels]);
    }

    /// <summary>Every pixel is unique: (x*10, y*10, 7), so tests can tell exactly which pixels were taken.</summary>
    public static TileImage Gradient(int width, int height)
    {
        var pixels = ImmutableArray.CreateBuilder<Rgb>(width * height);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
                pixels.Add(new Rgb((byte)(x * 10), (byte)(y * 10), 7));
        }

        return new TileImage(width, height, pixels.MoveToImmutable());
    }

    /// <summary>The black sides a tile at (column, row) of the grid must have.</summary>
    public static Side BorderAt(GridSize grid, int column, int row) =>
        (row == 0 ? Side.Top : Side.None)
        | (row == grid.Rows - 1 ? Side.Bottom : Side.None)
        | (column == 0 ? Side.Left : Side.None)
        | (column == grid.Columns - 1 ? Side.Right : Side.None);

    /// <summary>Images for a whole puzzle, numbered 1..N in row-major order.</summary>
    public static Dictionary<int, TileImage> ForGrid(GridSize grid, int tileSize = 4)
    {
        var images = new Dictionary<int, TileImage>();
        for (var row = 0; row < grid.Rows; row++)
        {
            for (var column = 0; column < grid.Columns; column++)
                images[(row * grid.Columns) + column + 1] = Filled(tileSize, tileSize, Grey, BorderAt(grid, column, row));
        }

        return images;
    }
}

internal sealed class FakeTileImageSource(IReadOnlyDictionary<int, TileImage> images) : ITileImageSource
{
    public Task<TileImage> LoadAsync(int tileNumber, CancellationToken cancellationToken) =>
        images.TryGetValue(tileNumber, out var image)
            ? Task.FromResult(image)
            : Task.FromException<TileImage>(new FileNotFoundException($"No tile {tileNumber}"));
}
