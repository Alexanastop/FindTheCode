namespace FindTheCode.Puzzle.Matching;

/// <summary>
/// How decisive a metric is on a tile set, measured without knowing the answer.
/// Computed by <see cref="MatchQualityAnalyzer"/>.
/// </summary>
/// <param name="Direction">"horizontal" (left → right) or "vertical" (top → bottom).</param>
/// <param name="BestBuddies">
/// Pairs (A, B) where B is A's best neighbour <i>and</i> A is B's best neighbour. In the jigsaw
/// literature mutual best matches are very likely correct (to be verified on this puzzle once it's
/// solved), so more is better; the ideal is <paramref name="TruePairs"/>.
/// </param>
/// <param name="TruePairs">How many adjacent pairs the grid really has in this direction.</param>
/// <param name="MedianRatio">Median of best ÷ second-best cost per tile (lower = clearer winner).</param>
/// <param name="P90Ratio">90th percentile of that ratio: how bad the hard cases are.</param>
internal sealed record MatchQuality(string Direction, int BestBuddies, int TruePairs, double MedianRatio, double P90Ratio)
{
    public double BestBuddyShare => TruePairs == 0 ? 0 : (double)BestBuddies / TruePairs;
}
