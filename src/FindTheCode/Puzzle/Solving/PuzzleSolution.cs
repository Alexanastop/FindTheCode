using FindTheCode.Puzzle.Models;

namespace FindTheCode.Puzzle.Solving;

/// <summary>
/// A complete arrangement: which tile sits at every grid position. Guaranteed valid on
/// construction: every position filled, every tile used exactly once, and every tile's border
/// role matching its position (corners in corners, top-edge tiles in the top row, ...).
/// </summary>
/// <remarks>Valid doesn't mean correct: seams can still be wrong. See <see cref="SolutionReport"/>.</remarks>
internal sealed class PuzzleSolution
{
    private readonly int[] _cells;                          // row-major tile numbers
    private readonly Dictionary<int, GridPosition> _positions;

    public PuzzleSolution(TileSet tileSet, IReadOnlyDictionary<GridPosition, int> placement)
    {
        ArgumentNullException.ThrowIfNull(tileSet);
        ArgumentNullException.ThrowIfNull(placement);
        TileSet = tileSet;
        Grid = tileSet.Grid;

        var problems = new List<string>();
        _cells = new int[Grid.TileCount];
        _positions = [];
        var byNumber = tileSet.Tiles.ToDictionary(t => t.Number);

        foreach (var position in Grid.Positions())
        {
            if (!placement.TryGetValue(position, out var number))
            {
                problems.Add($"{position} is empty");
                continue;
            }

            if (!byNumber.TryGetValue(number, out var tile))
            {
                problems.Add($"{position} holds unknown tile {number}");
                continue;
            }

            if (!_positions.TryAdd(number, position))
                problems.Add($"tile {number} is at both {_positions[number]} and {position}");

            var expectedRole = Grid.RoleAt(position);
            if (tile.Role != expectedRole)
                problems.Add($"tile {number} ({tile.Role}) can't sit at {position}, which needs {expectedRole}");

            _cells[Index(position)] = number;
        }

        var outside = placement.Keys.Where(p => !Grid.Contains(p)).ToList();
        if (outside.Count > 0)
            problems.Add($"positions outside the grid: {string.Join(", ", outside)}");

        if (problems.Count > 0)
            throw new InvalidOperationException($"Invalid solution: {string.Join("; ", problems.Take(10))}.");
    }

    public TileSet TileSet { get; }
    public GridSize Grid { get; }

    public int TileAt(GridPosition position) =>
        Grid.Contains(position)
            ? _cells[Index(position)]
            : throw new ArgumentOutOfRangeException(nameof(position), position, null);

    public GridPosition PositionOf(int tileNumber) =>
        _positions.TryGetValue(tileNumber, out var position)
            ? position
            : throw new ArgumentOutOfRangeException(nameof(tileNumber), tileNumber, null);

    private int Index(GridPosition position) => (position.Row * Grid.Columns) + position.Column;
}
