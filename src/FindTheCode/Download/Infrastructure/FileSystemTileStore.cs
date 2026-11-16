using FindTheCode.Common;
using FindTheCode.Download.Abstractions;

namespace FindTheCode.Download.Infrastructure;

/// <summary>
/// Stores tiles as "{n}.png" in a folder. Writes go to a temp file first and are then
/// renamed, so an interrupted run never leaves a half-written file that looks cached.
/// </summary>
internal sealed class FileSystemTileStore : ITileStore
{
    private readonly string _directory;

    public FileSystemTileStore(string directory)
    {
        _directory = Path.GetFullPath(directory);
        Directory.CreateDirectory(_directory);
    }

    public string DirectoryPath => _directory;

    public bool Contains(int tileNumber) => File.Exists(PathFor(tileNumber));

    public async Task SaveAsync(int tileNumber, byte[] content, CancellationToken cancellationToken)
    {
        var finalPath = PathFor(tileNumber);
        var tempPath = $"{finalPath}.{Guid.NewGuid():N}.tmp";   // unique, so concurrent writers never share a temp file

        try
        {
            await File.WriteAllBytesAsync(tempPath, content, cancellationToken);
            File.Move(tempPath, finalPath, overwrite: true);
        }
        finally
        {
            File.Delete(tempPath);   // no-op after a successful move; cleans up after a failed or cancelled write
        }
    }

    public void Remove(int tileNumber) => File.Delete(PathFor(tileNumber));   // no-op if it isn't there

    private string PathFor(int tileNumber) => Path.Combine(_directory, TileFileName.For(tileNumber));
}
