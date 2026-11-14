namespace FindTheCode.Puzzle.Models;

/// <summary>The puzzle grid in tiles, and how many tiles of each role it must contain.</summary>
internal sealed record GridSize
{
    public GridSize(int columns, int rows)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 2);   // a grid smaller than 2x2 has no distinct corners
        ArgumentOutOfRangeException.ThrowIfLessThan(rows, 2);
        Columns = columns;
        Rows = rows;
    }

    public int Columns { get; }
    public int Rows { get; }
    public int TileCount => Columns * Rows;

    public int ExpectedCount(TileRole role) => role switch
    {
        TileRole.TopLeftCorner or TileRole.TopRightCorner or TileRole.BottomLeftCorner or TileRole.BottomRightCorner => 1,
        TileRole.TopEdge or TileRole.BottomEdge => Columns - 2,
        TileRole.LeftEdge or TileRole.RightEdge => Rows - 2,
        TileRole.Interior => (Columns - 2) * (Rows - 2),
        TileRole.Invalid => 0,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, null),
    };
}
