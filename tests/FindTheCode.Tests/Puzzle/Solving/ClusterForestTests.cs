using FindTheCode.Puzzle;
using FindTheCode.Puzzle.Models;
using FindTheCode.Puzzle.Solving;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests.Puzzle.Solving;

public class ClusterForestTests
{
    /// <summary>Uniform tiles bordered for the grid, numbered row-major (1 = top-left).</summary>
    private static ClusterForest ForestFor(GridSize grid)
    {
        var analyzer = new TileAnalyzer();
        return new ClusterForest(TileSet.Create(grid, TileImages.ForGrid(grid).Select(kv => analyzer.Analyze(kv.Key, kv.Value))));
    }

    [Fact]
    public void TryJoin_Horizontal_PutsSecondRightOfFirst()
    {
        var sut = ForestFor(new GridSize(3, 3));   // 1 2 3 / 4 5 6 / 7 8 9

        Assert.True(sut.TryJoin(1, 2, horizontal: true));

        Assert.True(sut.InSameCluster(1, 2));
        Assert.Equal(sut.RelativePosition(1).Right, sut.RelativePosition(2));
        Assert.Equal(8, sut.Count);
    }

    [Fact]
    public void TryJoin_Vertical_PutsSecondBelowFirst()
    {
        var sut = ForestFor(new GridSize(3, 3));

        Assert.True(sut.TryJoin(2, 5, horizontal: false));

        Assert.Equal(sut.RelativePosition(2).Below, sut.RelativePosition(5));
    }

    [Fact]
    public void TryJoin_SameCluster_IsRejected()
    {
        var sut = ForestFor(new GridSize(3, 3));
        sut.TryJoin(1, 2, horizontal: true);

        Assert.False(sut.TryJoin(1, 2, horizontal: true));
        Assert.Equal(8, sut.Count);
    }

    [Fact]
    public void TryJoin_TwoTilesOnOnePosition_IsRejected()
    {
        var sut = ForestFor(new GridSize(3, 3));
        sut.TryJoin(1, 2, horizontal: true);   // 2 is right of 1

        Assert.False(sut.TryJoin(1, 5, horizontal: true));   // 5 would land where 2 is
        Assert.False(sut.InSameCluster(1, 5));
    }

    [Fact]
    public void TryJoin_TileLeftOfALeftBorder_IsRejected()
    {
        var sut = ForestFor(new GridSize(3, 3));

        // 1 (top-left corner) has a black left side; nothing can be left of it.
        Assert.False(sut.TryJoin(2, 1, horizontal: true));
    }

    [Fact]
    public void TryJoin_TileAboveATopBorder_IsRejected()
    {
        var sut = ForestFor(new GridSize(3, 3));

        Assert.False(sut.TryJoin(5, 2, horizontal: false));   // 2 is top-edge: nothing above it
    }

    [Fact]
    public void TryJoin_WiderThanTheGrid_IsRejected()
    {
        var sut = ForestFor(new GridSize(4, 4));   // 1..4 / 5..8 / 9..12 / 13..16; 5 is left-edge, 6, 7, 10, 11 interior

        Assert.True(sut.TryJoin(5, 6, horizontal: true));
        Assert.True(sut.TryJoin(6, 7, horizontal: true));
        Assert.True(sut.TryJoin(7, 10, horizontal: true));    // 4 wide: still fits

        Assert.False(sut.TryJoin(10, 11, horizontal: true));  // 5 wide: no
    }

    [Fact]
    public void TryJoin_OppositeBordersAtTheWrongDistance_IsRejected()
    {
        var sut = ForestFor(new GridSize(5, 3));   // 6 = left edge, 10 = right edge of the middle row

        // Left and right borders side by side would make the image 2 wide instead of 5.
        Assert.False(sut.TryJoin(6, 10, horizontal: true));
    }

    [Fact]
    public void TryJoin_BordersFromDifferentClustersMustAgree()
    {
        var sut = ForestFor(new GridSize(4, 4));
        Assert.True(sut.TryJoin(1, 5, horizontal: false));    // left column: 1 over 5
        Assert.True(sut.TryJoin(6, 10, horizontal: false));   // interior: 6 over 10

        // 9 (left edge) right of 6 would put a left border inside the cluster.
        Assert.False(sut.TryJoin(6, 9, horizontal: true));
        // 6 right of 5 keeps the left border on the outer edge.
        Assert.True(sut.TryJoin(5, 6, horizontal: true));
    }

    [Fact]
    public void Placement_SingleCluster_StartsAtTopLeft()
    {
        var sut = ForestFor(new GridSize(2, 2));
        Assert.True(sut.TryJoin(3, 4, horizontal: true));   // bottom row first: positions are relative
        Assert.True(sut.TryJoin(1, 2, horizontal: true));
        Assert.True(sut.TryJoin(1, 3, horizontal: false));

        var placement = sut.Placement();

        Assert.True(sut.IsSingleCluster);
        Assert.Equal(1, placement[new GridPosition(0, 0)]);
        Assert.Equal(2, placement[new GridPosition(1, 0)]);
        Assert.Equal(3, placement[new GridPosition(0, 1)]);
        Assert.Equal(4, placement[new GridPosition(1, 1)]);
    }

    [Fact]
    public void Placement_SeveralClusters_Throws()
    {
        var sut = ForestFor(new GridSize(2, 2));

        Assert.Throws<InvalidOperationException>(() => sut.Placement());
    }
}
