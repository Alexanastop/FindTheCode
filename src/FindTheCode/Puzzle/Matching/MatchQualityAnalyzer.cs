using FindTheCode.Puzzle.Models;

namespace FindTheCode.Puzzle.Matching;

/// <summary>Computes <see cref="MatchQuality"/> for a tile set and a cost table.</summary>
internal static class MatchQualityAnalyzer
{
    /// <summary>Uses the partner rankings <see cref="EdgeCompatibility"/> already computed.</summary>
    public static IReadOnlyList<MatchQuality> Measure(TileSet tileSet, EdgeCompatibility compatibility)
    {
        ArgumentNullException.ThrowIfNull(compatibility);
        return Measure(
            tileSet,
            compatibility.RightPartnersOf, compatibility.LeftPartnersOf,
            compatibility.BelowPartnersOf, compatibility.AbovePartnersOf);
    }

    /// <summary>Same, with raw cost functions (lets tests craft exact costs).</summary>
    internal static IReadOnlyList<MatchQuality> Measure(
        TileSet tileSet, Func<int, int, long> horizontalCost, Func<int, int, long> verticalCost)
    {
        ArgumentNullException.ThrowIfNull(tileSet);
        ArgumentNullException.ThrowIfNull(horizontalCost);
        ArgumentNullException.ThrowIfNull(verticalCost);

        // Rank only among tiles that can take part, as EdgeCompatibility does with Impossible.
        var canHaveRight = Numbers(tileSet, Side.Right);
        var canHaveLeft = Numbers(tileSet, Side.Left);
        var canHaveBelow = Numbers(tileSet, Side.Bottom);
        var canHaveAbove = Numbers(tileSet, Side.Top);

        return Measure(
            tileSet,
            a => PartnerRanking.Of(canHaveLeft, b => b == a ? EdgeCompatibility.Impossible : horizontalCost(a, b)),
            b => PartnerRanking.Of(canHaveRight, a => a == b ? EdgeCompatibility.Impossible : horizontalCost(a, b)),
            a => PartnerRanking.Of(canHaveAbove, b => b == a ? EdgeCompatibility.Impossible : verticalCost(a, b)),
            b => PartnerRanking.Of(canHaveBelow, a => a == b ? EdgeCompatibility.Impossible : verticalCost(a, b)));
    }

    private static List<MatchQuality> Measure(
        TileSet tileSet,
        Func<int, PartnerRanking> rightOf, Func<int, PartnerRanking> leftOf,
        Func<int, PartnerRanking> below, Func<int, PartnerRanking> above)
    {
        var grid = tileSet.Grid;
        return
        [
            Measure("horizontal", Numbers(tileSet, Side.Right), rightOf, leftOf, (grid.Columns - 1) * grid.Rows),
            Measure("vertical", Numbers(tileSet, Side.Bottom), below, above, grid.Columns * (grid.Rows - 1)),
        ];
    }

    /// <param name="firsts">Tiles that can have a neighbour on this side (border sides can't).</param>
    private static MatchQuality Measure(
        string direction, List<int> firsts, Func<int, PartnerRanking> forward, Func<int, PartnerRanking> backward, int truePairs)
    {
        var ratios = new List<double>(firsts.Count);
        var buddies = 0;
        foreach (var first in firsts)
        {
            var ranking = forward(first);
            ratios.Add(ranking.SecondCost == 0 ? 1 : (double)ranking.BestCost / ranking.SecondCost);
            if (ranking.Best != 0 && backward(ranking.Best).Best == first)
                buddies++;
        }

        ratios.Sort();
        return new MatchQuality(direction, buddies, truePairs, Percentile(ratios, 0.5), Percentile(ratios, 0.9));
    }

    private static List<int> Numbers(TileSet tileSet, Side side) =>
        [.. tileSet.Tiles.Where(t => !t.BlackSides.HasFlag(side)).Select(t => t.Number)];

    private static double Percentile(List<double> sorted, double p) =>
        sorted.Count == 0 ? 0 : sorted[Math.Min(sorted.Count - 1, (int)(sorted.Count * p))];
}
