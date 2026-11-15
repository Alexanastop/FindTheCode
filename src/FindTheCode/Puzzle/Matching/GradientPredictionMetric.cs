using FindTheCode.Puzzle.Models;

namespace FindTheCode.Puzzle.Matching;

/// <summary>
/// Predicts the pixel just across the seam from each side and measures the prediction error.
/// </summary>
/// <remarks>
/// From A's side, the next pixel is extrapolated linearly: <c>2·outer − inner</c>, and compared with
/// B's outer pixel; the same is done from B's side towards A. A seam inside a smooth gradient
/// costs ~0, which <see cref="ColourDifferenceMetric"/> can't do.
/// Symmetric in the roles of A and B (each side predicts the other, with equal weight). That does
/// <i>not</i> mean the cost of B right of A equals the cost of A right of B: those are different seams.
/// </remarks>
internal sealed class GradientPredictionMetric : IEdgeMetric
{
    public string Name => "gradient prediction";

    public long Dissimilarity(Edge first, Edge second)
    {
        EdgeMetricGuard.EnsureFacing(first, second);

        long sum = 0;
        for (var i = 0; i < first.Length; i++)
        {
            Rgb a = first.Outer[i], aInner = first.Inner[i];
            Rgb b = second.Outer[i], bInner = second.Inner[i];

            sum += PredictionError(a, aInner, b);   // A predicts B
            sum += PredictionError(b, bInner, a);   // B predicts A
        }

        return sum;
    }

    private static long PredictionError(Rgb outer, Rgb inner, Rgb actual)
    {
        // Ints, not bytes: the prediction can fall outside 0..255.
        int dr = (2 * outer.R) - inner.R - actual.R;
        int dg = (2 * outer.G) - inner.G - actual.G;
        int db = (2 * outer.B) - inner.B - actual.B;
        return (dr * dr) + (dg * dg) + (db * db);
    }
}
