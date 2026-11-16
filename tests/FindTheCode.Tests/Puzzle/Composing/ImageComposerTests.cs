using FindTheCode.Puzzle.Composing;
using FindTheCode.Puzzle.Models;
using FindTheCode.Puzzle.Solving;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests.Puzzle.Composing;

public class ImageComposerTests
{
    private static readonly GridSize Grid = new(columns: 5, rows: 4);
    private const int TileSize = 6;

    /// <summary>What SyntheticPuzzle cut the tiles from: the picture with a 1px black frame.</summary>
    private static Rgb Original(int x, int y)
    {
        int width = Grid.Columns * TileSize, height = Grid.Rows * TileSize;
        return x == 0 || y == 0 || x == width - 1 || y == height - 1 ? TileImages.Black : SyntheticPuzzle.WavePicture(x, y);
    }

    [Fact]
    public void Compose_TrueArrangement_ReproducesTheOriginalPicturePixelForPixel()
    {
        var (puzzle, truth) = SyntheticPuzzle.CreateShuffled(Grid, TileSize, SyntheticPuzzle.WavePicture, shuffleSeed: 21);

        var image = ImageComposer.Compose(new PuzzleSolution(puzzle, truth));

        Assert.Equal((30, 24), (image.Width, image.Height));
        for (var y = 0; y < image.Height; y++)
        {
            for (var x = 0; x < image.Width; x++)
                Assert.Equal(Original(x, y), image[x, y]);
        }
    }

    [Fact]
    public void Compose_SwappedTiles_SwapsTheirPixels()
    {
        var (puzzle, truth) = SyntheticPuzzle.CreateShuffled(Grid, TileSize, SyntheticPuzzle.WavePicture, shuffleSeed: 22);
        var a = new GridPosition(1, 1);
        var b = new GridPosition(3, 2);
        (truth[a], truth[b]) = (truth[b], truth[a]);

        var image = ImageComposer.Compose(new PuzzleSolution(puzzle, truth));

        // Top-left pixel of position a now shows what was at position b, and vice versa.
        Assert.Equal(Original(b.Column * TileSize, b.Row * TileSize), image[a.Column * TileSize, a.Row * TileSize]);
        Assert.Equal(Original(a.Column * TileSize, a.Row * TileSize), image[b.Column * TileSize, b.Row * TileSize]);
        Assert.Equal(Original(0, 0), image[0, 0]);   // untouched elsewhere
    }

    [Fact]
    public void ComposedImage_WrongByteCount_Throws() =>
        Assert.Throws<ArgumentException>(() => new ComposedImage(2, 2, new byte[11]));

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(2, 0)]
    [InlineData(0, 2)]
    public void ComposedImage_PixelOutsideImage_Throws(int x, int y)
    {
        var image = new ComposedImage(2, 2, new byte[12]);

        Assert.Throws<ArgumentOutOfRangeException>(() => image[x, y]);
    }

    [Fact]
    public void ComposedImage_IndexerReadsInterleavedRgb()
    {
        var image = new ComposedImage(2, 1, [1, 2, 3, 4, 5, 6]);

        Assert.Equal(new Rgb(4, 5, 6), image[1, 0]);
        Assert.Equal(6, image.Rgb.Length);
    }
}
