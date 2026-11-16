using FindTheCode.Puzzle.Models;
using FindTheCode.Puzzle.Solving;

namespace FindTheCode.Tests;

public class AppFailureTests
{
    public static TheoryData<Exception, int> ExpectedFailures => new()
    {
        { new PuzzleDataException("tile 7 is corrupt"), (int)ExitCode.InvalidTiles },
        { new PuzzleUnsolvableException("12 clusters left"), (int)ExitCode.Unsolvable },
        { new DirectoryNotFoundException("D:\\out"), (int)ExitCode.OutputFailed },   // the README example before the fix
        { new IOException("file in use"), (int)ExitCode.OutputFailed },
        { new UnauthorizedAccessException("read-only folder"), (int)ExitCode.OutputFailed },
    };

    [Theory]
    [MemberData(nameof(ExpectedFailures))]
    public void From_ExpectedException_GivesExitCodeAndMessage(Exception exception, int expectedCode)
    {
        var failure = AppFailure.From(exception, cancellationRequested: false);

        Assert.NotNull(failure);
        Assert.Equal((ExitCode)expectedCode, failure.Code);
        Assert.Contains(exception.Message, failure.Message);
    }

    [Fact]
    public void From_CancellationTheUserAskedFor_IsCancelled()
    {
        var failure = AppFailure.From(new OperationCanceledException(), cancellationRequested: true);

        Assert.Equal(ExitCode.Cancelled, failure?.Code);
    }

    [Fact]
    public void From_CancellationNobodyAskedFor_IsABug()
    {
        // e.g. an HTTP timeout surfacing as TaskCanceledException: not "cancelled by the user".
        Assert.Null(AppFailure.From(new TaskCanceledException(), cancellationRequested: false));
    }

    [Fact]
    public void From_UnexpectedException_IsNotSwallowed()
    {
        Assert.Null(AppFailure.From(new InvalidOperationException("solver bug"), cancellationRequested: false));
        Assert.Null(AppFailure.From(new FormatException("parser bug"), cancellationRequested: false));
    }
}
