using System.Collections.Frozen;

namespace FindTheCode.Puzzle.Models;

/// <summary>
/// All tiles of the puzzle, guaranteed to fit the grid: one tile per number and exactly the
/// expected count per role. Construct with <see cref="Create"/>; an inconsistent set is rejected.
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

    public IReadOnlyList<Tile> WithRole(TileRole role) => _byRole.TryGetValue(role, out var tiles) ? tiles : [];

    public Tile TopLeft => WithRole(TileRole.TopLeftCorner)[0];
    public Tile TopRight => WithRole(TileRole.TopRightCorner)[0];
    public Tile BottomLeft => WithRole(TileRole.BottomLeftCorner)[0];
    public Tile BottomRight => WithRole(TileRole.BottomRightCorner)[0];

    public static TileSet Create(GridSize grid, IEnumerable<Tile> tiles)
    {
        ArgumentNullException.ThrowIfNull(grid);
        var list = tiles.OrderBy(t => t.Number).ToList();
        var problems = new List<string>();

        if (list.Count != grid.TileCount)
            problems.Add($"expected {grid.TileCount} tiles, got {list.Count}");

        var duplicates = list.GroupBy(t => t.Number).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (duplicates.Count > 0)
            problems.Add($"duplicate tile numbers: {string.Join(", ", duplicates)}");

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

/// <summary>The tiles on disk are inconsistent with the expected puzzle.</summary>
internal sealed class PuzzleDataException(string message) : Exception(message);
