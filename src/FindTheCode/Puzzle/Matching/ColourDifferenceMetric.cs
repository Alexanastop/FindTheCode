using FindTheCode.Puzzle.Models;

namespace FindTheCode.Puzzle.Matching;

/// <summary>
/// Baseline: sum of squared colour differences between the two outer lines.
/// </summary>
/// <remarks>
/// Simple, but it assumes neighbouring pixels have the same colour. On a gradient that changes
/// across the seam it prefers a flat edge over the true continuation.
/// </remarks>
internal sealed class ColourDifferenceMetric : IEdgeMetric
{
    public string Name => "colour difference";

    public long Dissimilarity(Edge first, Edge second)
    {
        EdgeMetricGuard.EnsureFacing(first, second);

        long sum = 0;
        for (var i = 0; i < first.Length; i++)
            sum += SquaredDistance(first.Outer[i], second.Outer[i]);
        return sum;
    }

    internal static long SquaredDistance(Rgb a, Rgb b)
    {
        int dr = a.R - b.R, dg = a.G - b.G, db = a.B - b.B;
        return (dr * dr) + (dg * dg) + (db * db);
    }
}
