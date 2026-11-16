using FindTheCode.Puzzle;
using FindTheCode.Puzzle.Models;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests.Puzzle.Models;

public class TileSetTests
{
    private static readonly GridSize Grid = new(columns: 4, rows: 3);
    private static readonly TileAnalyzer Analyzer = new();

    private static List<Tile> TilesFor(GridSize grid) =>
        [.. TileImages.ForGrid(grid).Select(kv => Analyzer.Analyze(kv.Key, kv.Value))];

    [Fact]
    public void Create_ConsistentTiles_GroupsByRoleAndFindsCorners()
    {
        var set = TileSet.Create(Grid, TilesFor(Grid));

        Assert.Equal(12, set.Tiles.Count);
        Assert.Equal(1, set.TopLeft.Number);
        Assert.Equal(4, set.TopRight.Number);
        Assert.Equal(9, set.BottomLeft.Number);
        Assert.Equal(12, set.BottomRight.Number);
        Assert.Equal([2, 3], set.WithRole(TileRole.TopEdge).Select(t => t.Number));
        Assert.Equal([6, 7], set.WithRole(TileRole.Interior).Select(t => t.Number));
        Assert.Empty(set.WithRole(TileRole.Invalid));
        Assert.Equal((4, 4), (set.TileWidth, set.TileHeight));
    }

    [Fact]
    public void Create_TilesOfDifferentSizes_ThrowsNamingTheOddOnes()
    {
        var tiles = TilesFor(Grid);
        tiles[6] = Analyzer.Analyze(7, TileImages.Filled(5, 4, TileImages.Grey));   // interior tile, one pixel wider

        var ex = Assert.Throws<PuzzleDataException>(() => TileSet.Create(Grid, tiles));

        Assert.Contains("tiles differ in size: most are 4x4, others 5x4 (e.g. 7)", ex.Message);
    }

    [Fact]
    public void Create_TilesAreOrderedByNumber()
    {
        var shuffled = TilesFor(Grid).OrderByDescending(t => t.Number);

        var set = TileSet.Create(Grid, shuffled);

        Assert.Equal(Enumerable.Range(1, 12), set.Tiles.Select(t => t.Number));
    }

    [Fact]
    public void Create_MissingTile_ThrowsWithCountAndRole()
    {
        var tiles = TilesFor(Grid).Where(t => t.Number != 6).ToList();

        var ex = Assert.Throws<PuzzleDataException>(() => TileSet.Create(Grid, tiles));

        Assert.Contains("expected 12 tiles, got 11", ex.Message);
        Assert.Contains("Interior: expected 2, got 1", ex.Message);
    }

    [Fact]
    public void Create_TwoTopLeftCorners_Throws()
    {
        var tiles = TilesFor(Grid);
        tiles[1] = Analyzer.Analyze(2, TileImages.Filled(4, 4, TileImages.Grey, Side.Top | Side.Left));   // tile 2 claims to be a corner

        var ex = Assert.Throws<PuzzleDataException>(() => TileSet.Create(Grid, tiles));

        Assert.Contains("TopLeftCorner: expected 1, got 2 (e.g. 1, 2)", ex.Message);
    }

    [Fact]
    public void Create_InvalidTile_Throws()
    {
        var tiles = TilesFor(Grid);
        tiles[5] = Analyzer.Analyze(6, TileImages.Filled(4, 4, TileImages.Grey, Side.Top | Side.Bottom));

        var ex = Assert.Throws<PuzzleDataException>(() => TileSet.Create(Grid, tiles));

        Assert.Contains("Invalid: expected 0, got 1 (e.g. 6)", ex.Message);
    }

    [Fact]
    public void Create_NullTiles_ThrowsArgumentNull() =>
        Assert.Throws<ArgumentNullException>(() => TileSet.Create(Grid, null!));

    [Fact]
    public void Create_NumberOutsideOneToN_Throws()
    {
        var tiles = TilesFor(Grid);
        tiles[11] = Analyzer.Analyze(99, TileImages.Filled(4, 4, TileImages.Grey, Side.Bottom | Side.Right));   // 99 instead of 12

        var ex = Assert.Throws<PuzzleDataException>(() => TileSet.Create(Grid, tiles));

        Assert.Contains("tile numbers outside 1..12: 99", ex.Message);
    }

    [Fact]
    public void Create_DuplicateNumbers_Throws()
    {
        var tiles = TilesFor(Grid);
        tiles[6] = tiles[5];   // tile 6 twice, tile 7 missing

        var ex = Assert.Throws<PuzzleDataException>(() => TileSet.Create(Grid, tiles));

        Assert.Contains("duplicate tile numbers: 6", ex.Message);
    }
}
