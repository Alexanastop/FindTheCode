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

    /// <summary>The role a tile must have to sit at <paramref name="position"/>.</summary>
    public TileRole RoleAt(GridPosition position)
    {
        if (!Contains(position))
            throw new ArgumentOutOfRangeException(nameof(position), position, $"Outside the {Columns}x{Rows} grid.");

        var sides = (position.Row == 0 ? Side.Top : Side.None)
            | (position.Row == Rows - 1 ? Side.Bottom : Side.None)
            | (position.Column == 0 ? Side.Left : Side.None)
            | (position.Column == Columns - 1 ? Side.Right : Side.None);
        return TileRoles.FromBlackSides(sides);
    }

    public bool Contains(GridPosition position) =>
        position.Column >= 0 && position.Column < Columns && position.Row >= 0 && position.Row < Rows;

    /// <summary>All positions, row by row.</summary>
    public IEnumerable<GridPosition> Positions()
    {
        for (var row = 0; row < Rows; row++)
        {
            for (var column = 0; column < Columns; column++)
                yield return new GridPosition(column, row);
        }
    }
}
