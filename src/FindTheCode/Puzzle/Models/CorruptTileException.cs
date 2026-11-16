namespace FindTheCode.Puzzle.Models;

/// <summary>
/// One tile file is missing, unreadable or not a valid image. Unlike other
/// <see cref="PuzzleDataException"/>s, it can be repaired by downloading that tile again.
/// </summary>
internal sealed class CorruptTileException : PuzzleDataException
{
    public CorruptTileException(int tileNumber, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        TileNumber = tileNumber;
    }

    public int TileNumber { get; }
}
