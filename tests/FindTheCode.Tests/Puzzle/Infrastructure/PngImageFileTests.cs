using FindTheCode.Puzzle.Composing;
using FindTheCode.Puzzle.Infrastructure;
using StbImageSharp;

namespace FindTheCode.Tests.Puzzle.Infrastructure;

public sealed class PngImageFileTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("FindTheCodeTests").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public async Task SaveAsync_WritesAPngThatDecodesToTheSamePixels()
    {
        byte[] rgb = [255, 0, 0, 0, 255, 0, 0, 0, 255, 10, 20, 30, 40, 50, 60, 70, 80, 90];   // 3x2
        var path = Path.Combine(_directory, "out.png");

        await PngImageFile.SaveAsync(new ComposedImage(3, 2, rgb), path);

        var decoded = ImageResult.FromMemory(await File.ReadAllBytesAsync(path), StbImageSharp.ColorComponents.RedGreenBlue);
        Assert.Equal((3, 2), (decoded.Width, decoded.Height));
        Assert.Equal(rgb, decoded.Data);
    }

    [Fact]
    public async Task SaveAsync_CreatesMissingFoldersAndLeavesNoTempFiles()
    {
        var path = Path.Combine(_directory, "nested", "deeper", "solution.png");

        await PngImageFile.SaveAsync(new ComposedImage(1, 1, [1, 2, 3]), path);

        Assert.True(File.Exists(path));
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task SaveAsync_Overwrites()
    {
        var path = Path.Combine(_directory, "solution.png");
        await PngImageFile.SaveAsync(new ComposedImage(1, 1, [1, 2, 3]), path);

        await PngImageFile.SaveAsync(new ComposedImage(2, 1, [4, 5, 6, 7, 8, 9]), path);

        var decoded = ImageResult.FromMemory(await File.ReadAllBytesAsync(path), StbImageSharp.ColorComponents.RedGreenBlue);
        Assert.Equal(2, decoded.Width);
    }

    [Fact]
    public async Task SaveAsync_Cancelled_WritesNothing()
    {
        var path = Path.Combine(_directory, "solution.png");
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => PngImageFile.SaveAsync(new ComposedImage(1, 1, [1, 2, 3]), path, cts.Token));

        Assert.Empty(Directory.GetFiles(_directory));
    }
}
