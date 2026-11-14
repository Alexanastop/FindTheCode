namespace FindTheCode.Puzzle.Models;

/// <summary>The tiles on disk can't be read or don't form the expected puzzle.</summary>
internal sealed class PuzzleDataException : Exception
{
    public PuzzleDataException(string message)
        : base(message)
    {
    }

    public PuzzleDataException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
