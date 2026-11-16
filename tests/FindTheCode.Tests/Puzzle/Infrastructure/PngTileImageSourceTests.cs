using FindTheCode.Common;
using FindTheCode.Puzzle.Infrastructure;
using FindTheCode.Puzzle.Models;
using StbImageWriteSharp;

namespace FindTheCode.Tests.Puzzle.Infrastructure;

public sealed class PngTileImageSourceTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("FindTheCodeTests").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private string PathFor(int tileNumber) => Path.Combine(_directory, TileFileName.For(tileNumber));

    private void WritePng(int tileNumber, int width, int height, byte[] pixels, ColorComponents components = ColorComponents.RedGreenBlue)
    {
        using var stream = File.Create(PathFor(tileNumber));
        new ImageWriter().WritePng(pixels, width, height, components, stream);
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
    public async Task LoadAsync_MissingFile_ThrowsCorruptTileWithTileNumber()
    {
        var sut = new PngTileImageSource(_directory);

        var ex = await Assert.ThrowsAsync<CorruptTileException>(() => sut.LoadAsync(99, CancellationToken.None));

        Assert.Contains("Tile 99", ex.Message);
        Assert.Equal(99, ex.TileNumber);
        Assert.Contains(PathFor(99), ex.Message);   // the app re-downloads it; if that fails too, the user sees which file
        Assert.IsType<FileNotFoundException>(ex.InnerException);
    }

    [Fact]
    public async Task LoadAsync_CorruptPng_ThrowsCorruptTileWithTileNumber()
    {
        await File.WriteAllBytesAsync(PathFor(733), [0x89, 0x50, 0x4E, 0x47, 1, 2, 3]);   // PNG signature start, then garbage
        var sut = new PngTileImageSource(_directory);

        var ex = await Assert.ThrowsAsync<CorruptTileException>(() => sut.LoadAsync(733, CancellationToken.None));

        Assert.Contains("Tile 733", ex.Message);
        Assert.Equal(733, ex.TileNumber);
        Assert.Contains(PathFor(733), ex.Message);
        Assert.NotNull(ex.InnerException);
    }

    [Fact]
    public async Task LoadAsync_ImageSmallerThan2x2_ThrowsCorruptTile()
    {
        WritePng(4, 1, 1, [1, 2, 3]);   // decodes fine, but can't have an outer and inner edge line
        var sut = new PngTileImageSource(_directory);

        var ex = await Assert.ThrowsAsync<CorruptTileException>(() => sut.LoadAsync(4, CancellationToken.None));

        Assert.Contains("Tile 4", ex.Message);
    }

    [Fact]
    public async Task LoadAsync_Cancelled_ThrowsOperationCanceledNotPuzzleData()
    {
        WritePng(1, 2, 2, [.. new byte[12]]);
        var sut = new PngTileImageSource(_directory);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sut.LoadAsync(1, cts.Token));
    }
}
