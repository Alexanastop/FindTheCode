using FindTheCode.Puzzle.Models;

namespace FindTheCode.Puzzle.Matching;

/// <summary>Computes <see cref="MatchQuality"/> for a tile set and a cost table.</summary>
internal static class MatchQualityAnalyzer
{
    public static IReadOnlyList<MatchQuality> Measure(TileSet tileSet, EdgeCompatibility compatibility)
    {
        ArgumentNullException.ThrowIfNull(compatibility);
        return Measure(tileSet, compatibility.Horizontal, compatibility.Vertical);
    }

    /// <summary>Same, with raw cost functions (lets tests craft exact costs).</summary>
    internal static IReadOnlyList<MatchQuality> Measure(
        TileSet tileSet, Func<int, int, long> horizontalCost, Func<int, int, long> verticalCost)
    {
        ArgumentNullException.ThrowIfNull(tileSet);
        var grid = tileSet.Grid;

        return
        [
            Measure("horizontal", tileSet, Side.Right, Side.Left, horizontalCost, (grid.Columns - 1) * grid.Rows),
            Measure("vertical", tileSet, Side.Bottom, Side.Top, verticalCost, grid.Columns * (grid.Rows - 1)),
        ];
    }

    private static MatchQuality Measure(
        string direction, TileSet tileSet, Side firstSide, Side secondSide, Func<int, int, long> cost, int truePairs)
    {
        // Only tiles that can have a neighbour on that side take part (border sides can't).
        var firsts = tileSet.Tiles.Where(t => !t.BlackSides.HasFlag(firstSide)).Select(t => t.Number).ToList();
        var seconds = tileSet.Tiles.Where(t => !t.BlackSides.HasFlag(secondSide)).Select(t => t.Number).ToList();

        var bestSecondOf = new Dictionary<int, int>();
        var ratios = new List<double>(firsts.Count);
        foreach (var first in firsts)
        {
            var (best, bestCost, secondBestCost) = TwoLowest(seconds, s => s == first ? EdgeCompatibility.Impossible : cost(first, s));
            bestSecondOf[first] = best;
            ratios.Add(secondBestCost == 0 ? 1 : (double)bestCost / secondBestCost);
        }

        var bestFirstOf = seconds.ToDictionary(
            second => second,
            second => TwoLowest(firsts, f => f == second ? EdgeCompatibility.Impossible : cost(f, second)).Best);

        var buddies = bestSecondOf.Count(kv => bestFirstOf.TryGetValue(kv.Value, out var back) && back == kv.Key);

        ratios.Sort();
        return new MatchQuality(direction, buddies, truePairs, Percentile(ratios, 0.5), Percentile(ratios, 0.9));
    }

    private static (int Best, long BestCost, long SecondCost) TwoLowest(List<int> candidates, Func<int, long> cost)
    {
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

        return (best, bestCost, secondCost);
    }

    private static double Percentile(List<double> sorted, double p) =>
        sorted.Count == 0 ? 0 : sorted[Math.Min(sorted.Count - 1, (int)(sorted.Count * p))];
}
