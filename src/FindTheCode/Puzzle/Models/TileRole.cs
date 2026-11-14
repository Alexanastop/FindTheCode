namespace FindTheCode.Puzzle.Models;

/// <summary>Where a tile belongs in the grid, known from which of its sides are black border.</summary>
internal enum TileRole
{
    Invalid = 0,   // a combination of black sides that can't occur in the grid (e.g. top and bottom)
    Interior,
    TopEdge,
    RightEdge,
    BottomEdge,
    LeftEdge,
    TopLeftCorner,
    TopRightCorner,
    BottomLeftCorner,
    BottomRightCorner,
}

internal static class TileRoles
{
    public static TileRole FromBlackSides(Side blackSides) => blackSides switch
    {
        Side.None => TileRole.Interior,
        Side.Top => TileRole.TopEdge,
        Side.Right => TileRole.RightEdge,
        Side.Bottom => TileRole.BottomEdge,
        Side.Left => TileRole.LeftEdge,
        Side.Top | Side.Left => TileRole.TopLeftCorner,
        Side.Top | Side.Right => TileRole.TopRightCorner,
        Side.Bottom | Side.Left => TileRole.BottomLeftCorner,
        Side.Bottom | Side.Right => TileRole.BottomRightCorner,
        _ => TileRole.Invalid,
    };
}
