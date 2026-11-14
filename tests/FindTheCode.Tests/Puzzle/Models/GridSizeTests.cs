using FindTheCode.Puzzle.Models;

namespace FindTheCode.Tests.Puzzle.Models;

public class GridSizeTests
{
    [Fact]
    public void ExpectedCount_ForTheRealPuzzle_MatchesStep2Findings()
    {
        var grid = new GridSize(columns: 40, rows: 30);

        Assert.Equal(1200, grid.TileCount);
        Assert.Equal(1, grid.ExpectedCount(TileRole.TopLeftCorner));
        Assert.Equal(38, grid.ExpectedCount(TileRole.TopEdge));
        Assert.Equal(38, grid.ExpectedCount(TileRole.BottomEdge));
        Assert.Equal(28, grid.ExpectedCount(TileRole.LeftEdge));
        Assert.Equal(28, grid.ExpectedCount(TileRole.RightEdge));
        Assert.Equal(1064, grid.ExpectedCount(TileRole.Interior));
        Assert.Equal(0, grid.ExpectedCount(TileRole.Invalid));
    }

    [Theory]
    [InlineData(2, 2)]
    [InlineData(5, 3)]
    [InlineData(40, 30)]
    public void ExpectedCounts_AddUpToTileCount(int columns, int rows)
    {
        var grid = new GridSize(columns, rows);

        Assert.Equal(grid.TileCount, Enum.GetValues<TileRole>().Sum(grid.ExpectedCount));
    }

    [Theory]
    [InlineData(1, 5)]
    [InlineData(5, 1)]
    public void Constructor_SmallerThan2x2_Throws(int columns, int rows) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new GridSize(columns, rows));
}
