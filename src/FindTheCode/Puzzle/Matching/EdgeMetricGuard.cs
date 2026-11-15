using FindTheCode.Puzzle.Models;

namespace FindTheCode.Puzzle.Matching;

/// <summary>Argument checks shared by every <see cref="IEdgeMetric"/>.</summary>
internal static class EdgeMetricGuard
{
    /// <summary>Checks the two edges can actually touch: opposite sides and equal length.</summary>
    public static void EnsureFacing(Edge first, Edge second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        var facing = (first.Side, second.Side) is (Side.Right, Side.Left) or (Side.Bottom, Side.Top);
        if (!facing)
            throw new ArgumentException($"A {first.Side} edge can't touch a {second.Side} edge; expected (Right, Left) or (Bottom, Top).", nameof(second));
        if (first.Length != second.Length)
            throw new ArgumentException($"Edges differ in length: {first.Length} and {second.Length}.", nameof(second));
    }
}
