using FindTheCode.Download;
using FindTheCode.Download.Abstractions;
using FindTheCode.Download.Infrastructure;
using FindTheCode.Download.Models;

namespace FindTheCode.Tests.Download.Infrastructure;

public sealed class FileSystemTileStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "FindTheCodeTests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void Constructor_DirectoryMissing_CreatesIt()
    {
        _ = new FileSystemTileStore(_directory);

        Assert.True(Directory.Exists(_directory));
    }

    [Fact]
    public void Contains_TileNotSaved_ReturnsFalse()
    {
        var sut = new FileSystemTileStore(_directory);

        Assert.False(sut.Contains(1));
    }

    [Fact]
    public async Task SaveAsync_WritesFileAndContainsReturnsTrue()
    {
        var sut = new FileSystemTileStore(_directory);
        byte[] content = [1, 2, 3];

        await sut.SaveAsync(7, content, CancellationToken.None);

        Assert.True(sut.Contains(7));
        Assert.Equal(content, await File.ReadAllBytesAsync(Path.Combine(_directory, "7.png")));
    }

    [Fact]
    public async Task Remove_DeletesTheTileSoItIsDownloadedAgain()
    {
        var sut = new FileSystemTileStore(_directory);
        await sut.SaveAsync(5, [1, 2, 3], CancellationToken.None);

        sut.Remove(5);

        Assert.False(sut.Contains(5));
    }

    [Fact]
    public void Remove_MissingTile_IsANoOp()
    {
        var sut = new FileSystemTileStore(_directory);

        sut.Remove(42);

        Assert.False(sut.Contains(42));
    }

    [Fact]
    public async Task SaveAsync_LeavesNoTempFilesBehind()
    {
        var sut = new FileSystemTileStore(_directory);

        await sut.SaveAsync(1, [1], CancellationToken.None);
        await sut.SaveAsync(1, [2], CancellationToken.None);   // overwrite

        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
        Assert.Equal([2], await File.ReadAllBytesAsync(Path.Combine(_directory, "1.png")));
    }

    [Fact]
    public async Task SaveAsync_Cancelled_LeavesNeitherTileNorTempFile()
    {
        var sut = new FileSystemTileStore(_directory);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sut.SaveAsync(3, [1, 2, 3], cts.Token));

        Assert.False(sut.Contains(3));
        Assert.Empty(Directory.GetFiles(_directory));
    }
}
