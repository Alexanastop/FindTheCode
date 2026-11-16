using System.Collections.Frozen;

namespace FindTheCode.Puzzle.Models;

/// <summary>
/// All tiles of the puzzle, guaranteed to fit the grid: one tile per number, one shared tile size,
/// and exactly the expected count per role. Construct with <see cref="Create"/>; an inconsistent
/// set is rejected.
/// </summary>
internal sealed class TileSet
{
    private readonly FrozenDictionary<TileRole, IReadOnlyList<Tile>> _byRole;

    private TileSet(GridSize grid, IReadOnlyList<Tile> tiles, FrozenDictionary<TileRole, IReadOnlyList<Tile>> byRole)
    {
        Grid = grid;
        Tiles = tiles;
        _byRole = byRole;
    }

    public GridSize Grid { get; }
    public IReadOnlyList<Tile> Tiles { get; }

    /// <summary>Width of every tile in pixels (all tiles are guaranteed to share one size).</summary>
    public int TileWidth => Tiles[0].Image.Width;

    /// <summary>Height of every tile in pixels.</summary>
    public int TileHeight => Tiles[0].Image.Height;

    public IReadOnlyList<Tile> WithRole(TileRole role) => _byRole.TryGetValue(role, out var tiles) ? tiles : [];

    public Tile TopLeft => WithRole(TileRole.TopLeftCorner)[0];
    public Tile TopRight => WithRole(TileRole.TopRightCorner)[0];
    public Tile BottomLeft => WithRole(TileRole.BottomLeftCorner)[0];
    public Tile BottomRight => WithRole(TileRole.BottomRightCorner)[0];

    public static TileSet Create(GridSize grid, IEnumerable<Tile> tiles)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(tiles);
        var list = tiles.OrderBy(t => t.Number).ToList();
        var problems = new List<string>();

        if (list.Count != grid.TileCount)
            problems.Add($"expected {grid.TileCount} tiles, got {list.Count}");

        var duplicates = list.GroupBy(t => t.Number).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (duplicates.Count > 0)
            problems.Add($"duplicate tile numbers: {string.Join(", ", duplicates)}");

        // Matching and solving index tiles by number - 1, so numbers must be exactly 1..N.
        var outOfRange = list.Where(t => t.Number > grid.TileCount).Select(t => t.Number).Take(5).ToList();
        if (outOfRange.Count > 0)
            problems.Add($"tile numbers outside 1..{grid.TileCount}: {string.Join(", ", outOfRange)}");

        // Edges are compared index by index, so every tile must have the same size.
        var sizes = list.GroupBy(t => (t.Image.Width, t.Image.Height)).OrderByDescending(g => g.Count()).ToList();
        if (sizes.Count > 1)
        {
            var odd = sizes.Skip(1).Select(g => $"{g.Key.Width}x{g.Key.Height} (e.g. {string.Join(", ", g.Take(5).Select(t => t.Number))})");
            problems.Add($"tiles differ in size: most are {sizes[0].Key.Width}x{sizes[0].Key.Height}, others {string.Join("; ", odd)}");
        }

        var byRole = list.GroupBy(t => t.Role).ToFrozenDictionary(g => g.Key, g => (IReadOnlyList<Tile>)[.. g]);

        foreach (var role in Enum.GetValues<TileRole>())
        {
            var actual = byRole.TryGetValue(role, out var ofRole) ? ofRole.Count : 0;
            var expected = grid.ExpectedCount(role);
            if (actual != expected)
            {
                var sample = ofRole is null ? "" : $" (e.g. {string.Join(", ", ofRole.Take(5).Select(t => t.Number))})";
                problems.Add($"{role}: expected {expected}, got {actual}{sample}");
            }
        }

        return problems.Count == 0
            ? new TileSet(grid, list, byRole)
            : throw new PuzzleDataException($"Tiles don't fit a {grid.Columns}x{grid.Rows} grid: {string.Join("; ", problems)}.");
    }
}
