using System.Text;
using FindTheCode.Common;

namespace FindTheCode.Tests.Common;

public sealed class OutputFileTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("FindTheCodeTests").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private static Func<Stream, CancellationToken, Task> Text(string content) =>
        (stream, ct) => stream.WriteAsync(Encoding.UTF8.GetBytes(content), ct).AsTask();

    [Fact]
    public async Task WriteAtomically_MissingFolder_CreatesIt()
    {
        var path = Path.Combine(_directory, "out", "deeper", "file.txt");

        await OutputFile.WriteAtomicallyAsync(path, Text("hello"));

        Assert.Equal("hello", await File.ReadAllTextAsync(path));
    }

    [Fact]
    public async Task WriteAtomically_ExistingFile_IsReplaced()
    {
        var path = Path.Combine(_directory, "file.txt");
        await File.WriteAllTextAsync(path, "old");

        await OutputFile.WriteAtomicallyAsync(path, Text("new"));

        Assert.Equal("new", await File.ReadAllTextAsync(path));
    }

    [Fact]
    public async Task WriteAtomically_FailureHalfway_LeavesThePreviousFileAndNoTemp()
    {
        var path = Path.Combine(_directory, "file.txt");
        await File.WriteAllTextAsync(path, "previous good content");

        await Assert.ThrowsAsync<InvalidOperationException>(() => OutputFile.WriteAtomicallyAsync(path, async (stream, ct) =>
        {
            await stream.WriteAsync("half a fi"u8.ToArray(), ct);
            throw new InvalidOperationException("encoder failed");
        }));

        Assert.Equal("previous good content", await File.ReadAllTextAsync(path));
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }

    [Fact]
    public async Task WriteAtomically_FailureHalfway_WithNoPreviousFile_LeavesNothing()
    {
        var path = Path.Combine(_directory, "file.txt");

        await Assert.ThrowsAsync<InvalidOperationException>(() => OutputFile.WriteAtomicallyAsync(path, (_, _) => throw new InvalidOperationException()));

        Assert.Empty(Directory.GetFiles(_directory));
    }

    [Fact]
    public async Task WriteAtomically_TargetLockedByAnotherProgram_FailsWithADiskErrorAndNoTemp()
    {
        if (!OperatingSystem.IsWindows())
            return;   // only Windows locks open files; Linux (CI) lets the rename through

        var path = Path.Combine(_directory, "locked.txt");
        await File.WriteAllTextAsync(path, "in use");
        await using var holder = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);   // e.g. an image viewer

        var ex = await Assert.ThrowsAsync<IOException>(() => OutputFile.WriteAtomicallyAsync(path, Text("new")));

        // Windows reports a locked rename target as UnauthorizedAccessException, whose message has no
        // path; it's wrapped in an IOException that names the file.
        Assert.Contains(path, ex.Message);
        Assert.NotNull(ex.InnerException);
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }

    [Fact]
    public async Task WriteAtomically_Cancelled_Throws()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => OutputFile.WriteAtomicallyAsync(Path.Combine(_directory, "file.txt"), Text("x"), cts.Token));

        Assert.Empty(Directory.GetFiles(_directory));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task WriteAtomically_BlankPath_Throws(string path) =>
        await Assert.ThrowsAsync<ArgumentException>(() => OutputFile.WriteAtomicallyAsync(path, Text("x")));

    [Fact]
    public async Task WriteAtomically_PathEndingInSeparator_Throws() =>
        await Assert.ThrowsAsync<ArgumentException>(
            () => OutputFile.WriteAtomicallyAsync(_directory + Path.DirectorySeparatorChar, Text("x")));
}
