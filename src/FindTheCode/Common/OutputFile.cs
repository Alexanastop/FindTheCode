namespace FindTheCode.Common;

/// <summary>
/// The one way the app writes an output file: the folder is created if needed, and the content
/// goes to a temp file that is renamed only once it's complete, so a failure never leaves a
/// half-written file (and never destroys a previous good one).
/// </summary>
internal static class OutputFile
{
    /// <exception cref="ArgumentException">The path has no file name or no parent folder.</exception>
    /// <exception cref="IOException">
    /// The file can't be written (locked by another program, read-only, no permission); the message
    /// names the file and the original exception is kept as the inner exception.
    /// </exception>
    public static async Task WriteAtomicallyAsync(
        string path, Func<Stream, CancellationToken, Task> write, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(write);

        var fullPath = Path.GetFullPath(path);
        var folder = Path.GetDirectoryName(fullPath);
        if (string.IsNullOrEmpty(folder) || string.IsNullOrEmpty(Path.GetFileName(fullPath)))
            throw new ArgumentException($"'{path}' isn't a file path.", nameof(path));

        Directory.CreateDirectory(folder);
        var tempPath = $"{fullPath}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                await write(stream, cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }

            File.Move(tempPath, fullPath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The runtime's messages often omit the path ("Access to the path is denied."); say which file.
            throw new IOException($"Couldn't write {fullPath}: {ex.Message} Is it open in another program, or read-only?", ex);
        }
        finally
        {
            File.Delete(tempPath);   // no-op after a successful move
        }
    }
}
