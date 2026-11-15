using FindTheCode.Puzzle.Models;

namespace FindTheCode.Puzzle.Matching;

/// <summary>
/// Precomputed dissimilarity for every ordered pair of tiles, in both directions, so placement
/// can look costs up in O(1) instead of re-measuring edges (1200² pairs × 2 directions).
/// </summary>
internal sealed class EdgeCompatibility
{
    /// <summary>
    /// Cost of a pair that can never be adjacent: a tile next to itself, or a seam where either
    /// facing side is the black image border.
    /// </summary>
    public const long Impossible = long.MaxValue;

    private readonly long[] _horizontal;   // [left, right]: left.Right vs right.Left
    private readonly long[] _vertical;     // [top, bottom]: top.Bottom vs bottom.Top
    private readonly int _count;

    private EdgeCompatibility(string metricName, int count, long[] horizontal, long[] vertical)
    {
        MetricName = metricName;
        _count = count;
        _horizontal = horizontal;
        _vertical = vertical;
    }

    public string MetricName { get; }

    /// <summary>Cost of placing tile <paramref name="right"/> directly right of tile <paramref name="left"/>.</summary>
    public long Horizontal(int left, int right) => _horizontal[Index(left, right)];

    /// <summary>Cost of placing tile <paramref name="bottom"/> directly below tile <paramref name="top"/>.</summary>
    public long Vertical(int top, int bottom) => _vertical[Index(top, bottom)];

    public static EdgeCompatibility Build(TileSet tileSet, IEdgeMetric metric, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tileSet);
        ArgumentNullException.ThrowIfNull(metric);

        var tiles = tileSet.Tiles;   // ordered by number 1..N, so index = number - 1
        var n = tiles.Count;
        var horizontal = new long[n * n];
        var vertical = new long[n * n];

        Parallel.For(0, n, new ParallelOptions { CancellationToken = cancellationToken }, i =>
        {
            var a = tiles[i];
            for (var j = 0; j < n; j++)
            {
                if (i == j)
                {
                    horizontal[(i * n) + j] = Impossible;
                    vertical[(i * n) + j] = Impossible;
                    continue;
                }

                // A seam can't run along the image border: if either facing side is black, the
                // pair can never be adjacent, whatever the pixels say (dark photo edges can look
                // almost black and would otherwise score well).
                var b = tiles[j];
                horizontal[(i * n) + j] = a.BlackSides.HasFlag(Side.Right) || b.BlackSides.HasFlag(Side.Left)
                    ? Impossible
                    : metric.Dissimilarity(a.Right, b.Left);
                vertical[(i * n) + j] = a.BlackSides.HasFlag(Side.Bottom) || b.BlackSides.HasFlag(Side.Top)
                    ? Impossible
                    : metric.Dissimilarity(a.Bottom, b.Top);
            }
        });

        return new EdgeCompatibility(metric.Name, n, horizontal, vertical);
    }

    private int Index(int first, int second)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(first, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(first, _count);
        ArgumentOutOfRangeException.ThrowIfLessThan(second, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(second, _count);
        return ((first - 1) * _count) + (second - 1);
    }
}
