using FindTheCode.Puzzle.Models;

namespace FindTheCode.Puzzle.Solving;

/// <summary>
/// Clusters of tiles with positions relative to each other, merged only when the result can
/// still be part of the grid.
/// </summary>
/// <remarks>
/// Each cluster keeps its bounds and the column/row of each black border it contains, so a merge
/// is checked in O(tiles moved) instead of re-scanning the whole cluster. A merge is rejected if:
/// two tiles would share a position; the cluster would be wider or taller than the grid; a black
/// side wouldn't lie on the matching outer edge of the cluster; or a cluster holding two opposite
/// borders wouldn't be exactly as wide (or tall) as the grid.
/// </remarks>
internal sealed class ClusterForest
{
    private readonly GridSize _grid;
    private readonly Dictionary<int, Cluster> _clusterOf = [];

    public ClusterForest(TileSet tileSet)
    {
        ArgumentNullException.ThrowIfNull(tileSet);
        _grid = tileSet.Grid;
        foreach (var tile in tileSet.Tiles)
            _clusterOf[tile.Number] = new Cluster(tile.Number, tile.BlackSides);
        Count = tileSet.Tiles.Count;
    }

    public int Count { get; private set; }

    public bool IsSingleCluster => Count == 1;

    public bool InSameCluster(int first, int second) => _clusterOf[first] == _clusterOf[second];

    /// <summary>Position of <paramref name="tile"/> relative to the other tiles of its cluster.</summary>
    public GridPosition RelativePosition(int tile) => _clusterOf[tile].Positions[tile];

    /// <summary>Places <paramref name="second"/> right of (or below) <paramref name="first"/> if the clusters allow it.</summary>
    public bool TryJoin(int first, int second, bool horizontal)
    {
        var (a, b) = (_clusterOf[first], _clusterOf[second]);
        if (a == b)
            return false;   // already in one cluster: the earlier, more confident seam decided

        var target = horizontal ? a.Positions[first].Right : a.Positions[first].Below;
        var shift = new GridPosition(target.Column - b.Positions[second].Column, target.Row - b.Positions[second].Row);

        // Move the smaller cluster into the larger one.
        var (stay, move) = a.Positions.Count >= b.Positions.Count ? (a, b) : (b, a);
        if (move == a)
            shift = new GridPosition(-shift.Column, -shift.Row);

        if (!stay.CanAbsorb(move, shift, _grid))
            return false;

        stay.Absorb(move, shift);
        foreach (var tile in move.Positions.Keys)
            _clusterOf[tile] = stay;
        Count--;
        return true;
    }

    /// <summary>The single remaining cluster as grid positions (top-left at (0, 0)).</summary>
    public Dictionary<GridPosition, int> Placement()
    {
        if (!IsSingleCluster)
            throw new InvalidOperationException($"{Count} clusters remain; only a single cluster is a placement.");

        var cluster = _clusterOf.Values.First();
        return cluster.Tiles.ToDictionary(
            kv => new GridPosition(kv.Key.Column - cluster.MinColumn, kv.Key.Row - cluster.MinRow),
            kv => kv.Value);
    }

    private sealed class Cluster
    {
        public Cluster(int tile, Side blackSides)
        {
            var origin = new GridPosition(0, 0);
            Positions[tile] = origin;
            Tiles[origin] = tile;
            LeftBorder = blackSides.HasFlag(Side.Left) ? 0 : null;
            RightBorder = blackSides.HasFlag(Side.Right) ? 0 : null;
            TopBorder = blackSides.HasFlag(Side.Top) ? 0 : null;
            BottomBorder = blackSides.HasFlag(Side.Bottom) ? 0 : null;
        }

        public Dictionary<int, GridPosition> Positions { get; } = [];
        public Dictionary<GridPosition, int> Tiles { get; } = [];
        public int MinColumn { get; private set; }
        public int MaxColumn { get; private set; }
        public int MinRow { get; private set; }
        public int MaxRow { get; private set; }

        // Column/row where this cluster's black left/right/top/bottom sides are, if it has any.
        public int? LeftBorder { get; private set; }
        public int? RightBorder { get; private set; }
        public int? TopBorder { get; private set; }
        public int? BottomBorder { get; private set; }

        public bool CanAbsorb(Cluster other, GridPosition shift, GridSize grid)
        {
            foreach (var position in other.Positions.Values)
            {
                if (Tiles.ContainsKey(new GridPosition(position.Column + shift.Column, position.Row + shift.Row)))
                    return false;   // two tiles on one position
            }

            int minColumn = Math.Min(MinColumn, other.MinColumn + shift.Column), maxColumn = Math.Max(MaxColumn, other.MaxColumn + shift.Column);
            int minRow = Math.Min(MinRow, other.MinRow + shift.Row), maxRow = Math.Max(MaxRow, other.MaxRow + shift.Row);
            if (maxColumn - minColumn >= grid.Columns || maxRow - minRow >= grid.Rows)
                return false;   // larger than the grid

            if (!TryCombine(LeftBorder, other.LeftBorder, shift.Column, out var left) || (left is { } l && l != minColumn)
                || !TryCombine(RightBorder, other.RightBorder, shift.Column, out var right) || (right is { } r && r != maxColumn)
                || !TryCombine(TopBorder, other.TopBorder, shift.Row, out var top) || (top is { } t && t != minRow)
                || !TryCombine(BottomBorder, other.BottomBorder, shift.Row, out var bottom) || (bottom is { } b && b != maxRow))
            {
                return false;   // a black side not on the cluster's outer edge
            }

            if (left is { } leftColumn && right is { } rightColumn && rightColumn - leftColumn != grid.Columns - 1)
                return false;   // both side borders: width must be exactly the grid's
            if (top is { } topRow && bottom is { } bottomRow && bottomRow - topRow != grid.Rows - 1)
                return false;

            return true;
        }

        public void Absorb(Cluster other, GridPosition shift)
        {
            foreach (var (tile, position) in other.Positions)
            {
                var moved = new GridPosition(position.Column + shift.Column, position.Row + shift.Row);
                Positions[tile] = moved;
                Tiles[moved] = tile;
            }

            MinColumn = Math.Min(MinColumn, other.MinColumn + shift.Column);
            MaxColumn = Math.Max(MaxColumn, other.MaxColumn + shift.Column);
            MinRow = Math.Min(MinRow, other.MinRow + shift.Row);
            MaxRow = Math.Max(MaxRow, other.MaxRow + shift.Row);
            LeftBorder ??= other.LeftBorder + shift.Column;
            RightBorder ??= other.RightBorder + shift.Column;
            TopBorder ??= other.TopBorder + shift.Row;
            BottomBorder ??= other.BottomBorder + shift.Row;
        }

        /// <summary>Both clusters' border line (one shifted) must agree if both have one.</summary>
        private static bool TryCombine(int? mine, int? theirs, int shift, out int? combined)
        {
            var shifted = theirs + shift;
            combined = mine ?? shifted;
            return mine is null || shifted is null || mine == shifted;
        }
    }
}
