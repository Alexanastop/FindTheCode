using System.Collections.Immutable;
using FindTheCode.Puzzle.Models;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests.Puzzle.Models;

public class EdgeAndTileTests
{
    private static ImmutableArray<Rgb> Line(int length) => [.. Enumerable.Repeat(TileImages.Grey, length)];

    private static Edge EdgeOf(Side side, int length) => new(side, Line(length), Line(length));

    [Fact]
    public void Edge_OuterAndInnerOfDifferentLength_Throws() =>
        Assert.Throws<ArgumentException>(() => new Edge(Side.Top, Line(4), Line(3)));

    [Fact]
    public void Edge_Empty_Throws() =>
        Assert.Throws<ArgumentException>(() => new Edge(Side.Top, [], []));

    [Fact]
    public void Edge_MoreThanOneSide_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Edge(Side.Top | Side.Left, Line(4), Line(4)));

    [Fact]
    public void Tile_EdgeOnWrongSide_Throws()
    {
        var image = TileImages.Filled(4, 3, TileImages.Grey);

        // Left edge passed where the top edge is expected.
        Assert.Throws<ArgumentException>(() => new Tile(1, image,
            EdgeOf(Side.Left, 4), EdgeOf(Side.Right, 3), EdgeOf(Side.Bottom, 4), EdgeOf(Side.Left, 3), Side.None));
    }

    [Fact]
    public void Tile_EdgeLengthDoesNotMatchImage_Throws()
    {
        var image = TileImages.Filled(4, 3, TileImages.Grey);

        // Right edge must be as long as the image is tall (3), not 4.
        Assert.Throws<ArgumentException>(() => new Tile(1, image,
            EdgeOf(Side.Top, 4), EdgeOf(Side.Right, 4), EdgeOf(Side.Bottom, 4), EdgeOf(Side.Left, 3), Side.None));
    }

    [Fact]
    public void Tile_NumberBelowOne_Throws()
    {
        var image = TileImages.Filled(4, 3, TileImages.Grey);

        Assert.Throws<ArgumentOutOfRangeException>(() => new Tile(0, image,
            EdgeOf(Side.Top, 4), EdgeOf(Side.Right, 3), EdgeOf(Side.Bottom, 4), EdgeOf(Side.Left, 3), Side.None));
    }
}
