namespace FindTheCode.Puzzle.Models;

/// <summary>A tile with its four edges and the role its black border gives it.</summary>
internal sealed record Tile(int Number, TileImage Image, Edge Top, Edge Right, Edge Bottom, Edge Left, Side BlackSides)
{
    public TileRole Role => TileRoles.FromBlackSides(BlackSides);

    public Edge EdgeAt(Side side) => side switch
    {
        Side.Top => Top,
        Side.Right => Right,
        Side.Bottom => Bottom,
        Side.Left => Left,
        _ => throw new ArgumentOutOfRangeException(nameof(side), side, "Expected a single side."),
    };
}
