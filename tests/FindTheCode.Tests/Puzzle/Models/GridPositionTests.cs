using FindTheCode.Puzzle.Models;

namespace FindTheCode.Tests.Puzzle.Models;

public class GridPositionTests
{
    private static readonly GridSize Grid = new(columns: 4, rows: 3);

    [Fact]
    public void Neighbours_AreOneStepAway()
    {
        var p = new GridPosition(2, 1);

        Assert.Equal(new GridPosition(1, 1), p.Left);
        Assert.Equal(new GridPosition(3, 1), p.Right);
        Assert.Equal(new GridPosition(2, 0), p.Above);
        Assert.Equal(new GridPosition(2, 2), p.Below);
    }

    [Theory]
    [InlineData(0, 0, (int)TileRole.TopLeftCorner)]
    [InlineData(3, 0, (int)TileRole.TopRightCorner)]
    [InlineData(0, 2, (int)TileRole.BottomLeftCorner)]
    [InlineData(3, 2, (int)TileRole.BottomRightCorner)]
    [InlineData(1, 0, (int)TileRole.TopEdge)]
    [InlineData(2, 2, (int)TileRole.BottomEdge)]
    [InlineData(0, 1, (int)TileRole.LeftEdge)]
    [InlineData(3, 1, (int)TileRole.RightEdge)]
    [InlineData(1, 1, (int)TileRole.Interior)]
    public void RoleAt_FollowsTheBorder(int column, int row, int expectedRole) =>
        Assert.Equal((TileRole)expectedRole, Grid.RoleAt(new GridPosition(column, row)));

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(4, 0)]
    [InlineData(0, 3)]
    public void RoleAt_OutsideGrid_Throws(int column, int row)
    {
        Assert.False(Grid.Contains(new GridPosition(column, row)));
        Assert.Throws<ArgumentOutOfRangeException>(() => Grid.RoleAt(new GridPosition(column, row)));
    }

    [Fact]
    public void Positions_AreRowByRowAndComplete()
    {
        var positions = Grid.Positions().ToList();

        Assert.Equal(12, positions.Count);
        Assert.Equal(new GridPosition(0, 0), positions[0]);
        Assert.Equal(new GridPosition(0, 1), positions[4]);
        Assert.Equal(new GridPosition(3, 2), positions[^1]);
    }
}
