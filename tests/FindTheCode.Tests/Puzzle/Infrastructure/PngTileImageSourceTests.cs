using FindTheCode.Puzzle.Infrastructure;
using FindTheCode.Puzzle.Models;
using StbImageWriteSharp;

namespace FindTheCode.Tests.Puzzle.Infrastructure;

public sealed class PngTileImageSourceTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("FindTheCodeTests").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private void WritePng(int tileNumber, int width, int height, byte[] rgb, ColorComponents components = ColorComponents.RedGreenBlue)
    {
        using var stream = File.Create(Path.Combine(_directory, $"{tileNumber}.png"));
        new ImageWriter().WritePng(rgb, width, height, components, stream);
    }

    [Fact]
    public async Task LoadAsync_DecodesPixelsRowMajor()
    {
        // 2x2: red, green / blue, white
        WritePng(3, 2, 2, [255, 0, 0, 0, 255, 0, 0, 0, 255, 255, 255, 255]);
        var sut = new PngTileImageSource(_directory);

        var image = await sut.LoadAsync(3, CancellationToken.None);

        Assert.Equal((2, 2), (image.Width, image.Height));
        Assert.Equal(new Rgb(255, 0, 0), image[0, 0]);
        Assert.Equal(new Rgb(0, 255, 0), image[1, 0]);
        Assert.Equal(new Rgb(0, 0, 255), image[0, 1]);
        Assert.Equal(new Rgb(255, 255, 255), image[1, 1]);
    }

    [Fact]
    public async Task LoadAsync_RgbaPng_DropsAlpha()
    {
        // The real tiles are stored as RGBA (fully opaque); the source must still return plain RGB.
        WritePng(1, 2, 2, [10, 20, 30, 255, 40, 50, 60, 255, 70, 80, 90, 255, 1, 2, 3, 255], ColorComponents.RedGreenBlueAlpha);
        var sut = new PngTileImageSource(_directory);

        var image = await sut.LoadAsync(1, CancellationToken.None);

        Assert.Equal(new Rgb(40, 50, 60), image[1, 0]);
        Assert.Equal(new Rgb(1, 2, 3), image[1, 1]);
    }

    [Fact]
    public async Task LoadAsync_MissingFile_ThrowsFileNotFound()
    {
        var sut = new PngTileImageSource(_directory);

        await Assert.ThrowsAsync<FileNotFoundException>(() => sut.LoadAsync(99, CancellationToken.None));
    }
}
