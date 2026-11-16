using FindTheCode.Puzzle.Models;
using FindTheCode.Puzzle.Solving;

namespace FindTheCode;

/// <summary>An expected failure: what to tell the user and which exit code to return.</summary>
internal sealed record AppFailure(ExitCode Code, string Message)
{
    /// <summary>
    /// Maps the exceptions the app expects to a user-facing failure; anything else returns null and
    /// stays a crash, because it's a bug that should be seen with its stack trace.
    /// </summary>
    public static AppFailure? From(Exception exception, bool cancellationRequested)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception switch
        {
            OperationCanceledException when cancellationRequested =>
                new(ExitCode.Cancelled, "Cancelled. Run again to resume; cached tiles are skipped."),
            PuzzleDataException => new(ExitCode.InvalidTiles, $"Invalid tile data: {exception.Message}"),
            PuzzleUnsolvableException => new(ExitCode.Unsolvable, $"Not solved: {exception.Message}"),
            // OutputFile already says which file and why; other disk errors keep the runtime's message.
            IOException or UnauthorizedAccessException => new(ExitCode.OutputFailed, exception.Message),
            _ => null,
        };
    }
}
