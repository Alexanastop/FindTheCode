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

    /// <summary>A smooth but non-linear picture (waves), so seams have to be told apart by shape, not just slope.</summary>
    public static Rgb WavePicture(int x, int y) => new(
        (byte)(128 + (100 * Math.Sin(x / 7.0))),
        (byte)(128 + (100 * Math.Cos(y / 5.0))),
        (byte)(128 + (80 * Math.Sin((x + (2 * y)) / 9.0))));

    public static TileSet Create(GridSize grid, int tileSize, Func<int, int, Rgb> picture) =>
        CreateShuffled(grid, tileSize, picture, shuffleSeed: null).TileSet;

    /// <summary>
    /// Like <see cref="Create"/>, but tile numbers are shuffled (as in the real puzzle), so a solver
    /// can't succeed by accident from the numbering. Returns the true arrangement to check against.
    /// </summary>
    public static (TileSet TileSet, Dictionary<GridPosition, int> Truth) CreateShuffled(
        GridSize grid, int tileSize, Func<int, int, Rgb> picture, int? shuffleSeed)
    {
        var (images, truth) = Images(grid, tileSize, picture, shuffleSeed);
        var analyzer = new TileAnalyzer();
        return (TileSet.Create(grid, images.Select(kv => analyzer.Analyze(kv.Key, kv.Value))), truth);
    }

    /// <summary>The raw tile images (e.g. for a fake image source) and the true arrangement.</summary>
    public static (Dictionary<int, TileImage> Images, Dictionary<GridPosition, int> Truth) Images(
        GridSize grid, int tileSize, Func<int, int, Rgb> picture, int? shuffleSeed)
    {
        var numbers = Enumerable.Range(1, grid.TileCount).ToArray();
        if (shuffleSeed is { } seed)
            new Random(seed).Shuffle(numbers);

        var width = grid.Columns * tileSize;
        var height = grid.Rows * tileSize;
        var images = new Dictionary<int, TileImage>();
        var truth = new Dictionary<GridPosition, int>();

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

                var number = numbers[(row * grid.Columns) + column];
                truth[new GridPosition(column, row)] = number;
                images[number] = new TileImage(tileSize, tileSize, pixels.MoveToImmutable());
            }
        }

        return (images, truth);
    }
}
