using FindTheCode.Puzzle.Models;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests.Puzzle.Models;

public class TileImageTests
{
    [Fact]
    public void Indexer_ReadsRowMajorPixels()
    {
        var image = TileImages.Gradient(3, 2);

        Assert.Equal(new Rgb(20, 10, 7), image[2, 1]);
    }

    [Fact]
    public void Row_ReturnsPixelsLeftToRight()
    {
        var image = TileImages.Gradient(3, 2);

        Assert.Equal<Rgb>([new Rgb(0, 10, 7), new Rgb(10, 10, 7), new Rgb(20, 10, 7)], image.Row(1));
    }

    [Fact]
    public void Column_ReturnsPixelsTopToBottom()
    {
        var image = TileImages.Gradient(3, 2);

        Assert.Equal<Rgb>([new Rgb(20, 0, 7), new Rgb(20, 10, 7)], image.Column(2));
    }

    [Fact]
    public void Constructor_PixelCountMismatch_Throws() =>
        Assert.Throws<ArgumentException>(() => new TileImage(3, 3, [new Rgb(1, 2, 3)]));

    [Theory]
    [InlineData(1, 4)]
    [InlineData(4, 1)]
    public void Constructor_SmallerThan2x2_Throws(int width, int height) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new TileImage(width, height, [.. new Rgb[width * height]]));
}
