namespace FindTheCode.Puzzle.Matching;

/// <summary>A tile's best and runner-up partner across one side, by seam cost.</summary>
/// <param name="Best">The cheapest partner (0 if every partner is impossible).</param>
internal readonly record struct PartnerRanking(int Best, long BestCost, long SecondCost)
{
    /// <summary>Cost of the best partner that isn't <paramref name="tile"/>: "what else could go here".</summary>
    public long CostOfBestOtherThan(int tile) => Best == tile ? SecondCost : BestCost;

    /// <summary>The single place that ranks partners; everything else reuses it.</summary>
    public static PartnerRanking Of(IEnumerable<int> candidates, Func<int, long> cost)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(cost);

        int best = 0;
        long bestCost = long.MaxValue, secondCost = long.MaxValue;
        foreach (var candidate in candidates)
        {
            var c = cost(candidate);
            if (c < bestCost)
            {
                (secondCost, bestCost, best) = (bestCost, c, candidate);
            }
            else if (c < secondCost)
            {
                secondCost = c;
            }
        }

        return new PartnerRanking(best, bestCost, secondCost);
    }
}
