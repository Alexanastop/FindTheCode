namespace FindTheCode.Puzzle.Solving;

/// <summary>The solver couldn't assemble the tiles into one grid, even with every candidate seam.</summary>
internal sealed class PuzzleUnsolvableException : Exception
{
    public PuzzleUnsolvableException(string message)
        : base(message)
    {
    }

    public PuzzleUnsolvableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
