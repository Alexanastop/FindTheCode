namespace FindTheCode.Puzzle.Models;

/// <summary>A tile with its four edges and the role its black border gives it.</summary>
/// <remarks>
/// A class, not a record: a record's <c>with</c> could change <see cref="BlackSides"/> without the
/// pixels, leaving <see cref="Role"/> inconsistent with the image. Tiles are created by
/// <c>TileAnalyzer</c>, which derives the black sides from the edges.
/// </remarks>
internal sealed class Tile
{
    public Tile(int number, TileImage image, Edge top, Edge right, Edge bottom, Edge left, Side blackSides)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
        ArgumentNullException.ThrowIfNull(image);
        Number = number;
        Image = image;
        Top = Expect(top, Side.Top, image.Width);
        Right = Expect(right, Side.Right, image.Height);
        Bottom = Expect(bottom, Side.Bottom, image.Width);
        Left = Expect(left, Side.Left, image.Height);
        BlackSides = blackSides;
    }

    public int Number { get; }
    public TileImage Image { get; }
    public Edge Top { get; }
    public Edge Right { get; }
    public Edge Bottom { get; }
    public Edge Left { get; }
    public Side BlackSides { get; }

    public TileRole Role => TileRoles.FromBlackSides(BlackSides);

    public Edge EdgeAt(Side side) => side switch
    {
        Side.Top => Top,
        Side.Right => Right,
        Side.Bottom => Bottom,
        Side.Left => Left,
        _ => throw new ArgumentOutOfRangeException(nameof(side), side, "Expected a single side."),
    };

    public override string ToString() => $"Tile {Number} ({Role})";

    private static Edge Expect(Edge edge, Side side, int length)
    {
        ArgumentNullException.ThrowIfNull(edge);
        return edge.Side == side && edge.Length == length
            ? edge
            : throw new ArgumentException($"Expected the {side} edge with {length} pixels, got the {edge.Side} edge with {edge.Length}.", side.ToString());
    }
}
