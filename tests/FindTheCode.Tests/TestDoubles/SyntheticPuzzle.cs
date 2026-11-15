using System.Collections.Immutable;
using FindTheCode.Puzzle;
using FindTheCode.Puzzle.Models;

namespace FindTheCode.Tests.TestDoubles;

/// <summary>
/// Builds a real puzzle from a picture: adds a 1px black frame, cuts it into tiles numbered in
/// row-major order (so the right neighbour of n is n + 1 and the one below is n + columns),
/// and analyses them into a <see cref="TileSet"/>.
/// </summary>
internal static class SyntheticPuzzle
{
    /// <summary>A smooth picture: linear in x and y, so true seams cost exactly 0 for gradient prediction.</summary>
    public static Rgb LinearPicture(int x, int y) => new((byte)(x * 3), (byte)(y * 5), (byte)((x + y) * 2));

    public static TileSet Create(GridSize grid, int tileSize, Func<int, int, Rgb> picture)
    {
        var width = grid.Columns * tileSize;
        var height = grid.Rows * tileSize;
        var analyzer = new TileAnalyzer();
        var tiles = new List<Tile>();

        for (var row = 0; row < grid.Rows; row++)
        {
            for (var column = 0; column < grid.Columns; column++)
            {
                var pixels = ImmutableArray.CreateBuilder<Rgb>(tileSize * tileSize);
                for (var ty = 0; ty < tileSize; ty++)
                {
                    for (var tx = 0; tx < tileSize; tx++)
                    {
                        int x = (column * tileSize) + tx, y = (row * tileSize) + ty;
                        var onFrame = x == 0 || y == 0 || x == width - 1 || y == height - 1;
                        pixels.Add(onFrame ? TileImages.Black : picture(x, y));
                    }
                }

                var number = (row * grid.Columns) + column + 1;
                tiles.Add(analyzer.Analyze(number, new TileImage(tileSize, tileSize, pixels.MoveToImmutable())));
            }
        }

        return TileSet.Create(grid, tiles);
    }
}
