using FindTheCode.Puzzle;
using FindTheCode.Puzzle.Matching;
using FindTheCode.Puzzle.Models;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests.Puzzle.Matching;

public class MatchQualityTests
{
    private static TileSet UniformPuzzle(GridSize grid)
    {
        var analyzer = new TileAnalyzer();
        return TileSet.Create(grid, TileImages.ForGrid(grid).Select(kv => analyzer.Analyze(kv.Key, kv.Value)));
    }

    [Fact]
    public void Measure_PerfectMetric_FindsEveryTruePairAsBestBuddies()
    {
        var grid = new GridSize(columns: 4, rows: 3);
        var puzzle = SyntheticPuzzle.Create(grid, tileSize: 6, SyntheticPuzzle.LinearPicture);
        var compatibility = EdgeCompatibility.Build(puzzle, new GradientPredictionMetric());

        var quality = MatchQualityAnalyzer.Measure(puzzle, compatibility);

        var horizontal = Assert.Single(quality, q => q.Direction == "horizontal");
        var vertical = Assert.Single(quality, q => q.Direction == "vertical");
        Assert.Equal((9, 9), (horizontal.BestBuddies, horizontal.TruePairs));   // 3 seams x 3 rows
        Assert.Equal((8, 8), (vertical.BestBuddies, vertical.TruePairs));       // 4 columns x 2 seams
        Assert.Equal(1.0, horizontal.BestBuddyShare);
        Assert.Equal(0, horizontal.MedianRatio);   // true seams cost 0, so best / second is 0
    }

    [Fact]
    public void Measure_OneWrongBestMatch_IsNotCountedAsBuddy()
    {
        // 3x3 grid numbered row-major. Costs favour the true right neighbour (n + 1), except that
        // tile 4 prefers tile 6 (cost 1). Tile 6 still prefers its true left neighbour 5 (cost 0),
        // so 4 -> 6 isn't mutual: 5 of the 6 true horizontal seams are best buddies.
        var grid = new GridSize(3, 3);
        long Horizontal(int first, int second) =>
            (first, second) switch
            {
                (4, 6) => 1,
                (4, 5) => 5,
                _ => Math.Abs(second - (first + 1)) * 10,
            };

        var quality = MatchQualityAnalyzer.Measure(UniformPuzzle(grid), Horizontal, (_, _) => 0);

        var horizontal = Assert.Single(quality, q => q.Direction == "horizontal");
        Assert.Equal((5, 6), (horizontal.BestBuddies, horizontal.TruePairs));
    }

    [Fact]
    public void Measure_UniformTiles_HasNoConfidentMatches()
    {
        // Every interior edge is identical grey: every candidate costs the same, so ratios are 1.
        var puzzle = UniformPuzzle(new GridSize(columns: 4, rows: 4));
        var compatibility = EdgeCompatibility.Build(puzzle, new ColourDifferenceMetric());

        var quality = MatchQualityAnalyzer.Measure(puzzle, compatibility);

        Assert.All(quality, q => Assert.Equal(1.0, q.MedianRatio));
    }

    [Fact]
    public void BestBuddyShare_NoTruePairs_IsZero() =>
        Assert.Equal(0, new MatchQuality("horizontal", 0, 0, 0, 0).BestBuddyShare);
}
