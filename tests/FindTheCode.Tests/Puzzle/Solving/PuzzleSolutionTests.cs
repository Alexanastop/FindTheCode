using FindTheCode.Puzzle.Matching;
using FindTheCode.Puzzle.Models;
using FindTheCode.Puzzle.Solving;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests.Puzzle.Solving;

public class PuzzleSolutionTests
{
    private static readonly GridSize Grid = new(4, 3);

    private static (TileSet Puzzle, Dictionary<GridPosition, int> Truth) Puzzle() =>
        SyntheticPuzzle.CreateShuffled(Grid, tileSize: 6, SyntheticPuzzle.LinearPicture, shuffleSeed: 11);

    [Fact]
    public void Constructor_ValidPlacement_LooksUpBothWays()
    {
        var (puzzle, truth) = Puzzle();

        var solution = new PuzzleSolution(puzzle, truth);

        var position = new GridPosition(2, 1);
        Assert.Equal(truth[position], solution.TileAt(position));
        Assert.Equal(position, solution.PositionOf(truth[position]));
    }

    [Fact]
    public void Constructor_EmptyPosition_Throws()
    {
        var (puzzle, truth) = Puzzle();
        truth.Remove(new GridPosition(1, 1));

        var ex = Assert.Throws<InvalidOperationException>(() => new PuzzleSolution(puzzle, truth));

        Assert.Contains("(1, 1) is empty", ex.Message);
    }

    [Fact]
    public void Constructor_TileUsedTwice_Throws()
    {
        var (puzzle, truth) = Puzzle();
        truth[new GridPosition(2, 1)] = truth[new GridPosition(1, 1)];

        var ex = Assert.Throws<InvalidOperationException>(() => new PuzzleSolution(puzzle, truth));

        Assert.Contains($"tile {truth[new GridPosition(1, 1)]} is at both (1, 1) and (2, 1)", ex.Message);
    }

    [Fact]
    public void Constructor_TileInPositionOfWrongRole_Throws()
    {
        var (puzzle, truth) = Puzzle();
        (truth[new GridPosition(0, 0)], truth[new GridPosition(1, 1)]) = (truth[new GridPosition(1, 1)], truth[new GridPosition(0, 0)]);

        var ex = Assert.Throws<InvalidOperationException>(() => new PuzzleSolution(puzzle, truth));

        Assert.Contains("can't sit at (0, 0), which needs TopLeftCorner", ex.Message);
    }

    [Fact]
    public void Constructor_PositionOutsideGrid_Throws()
    {
        var (puzzle, truth) = Puzzle();
        truth[new GridPosition(9, 9)] = 1;

        var ex = Assert.Throws<InvalidOperationException>(() => new PuzzleSolution(puzzle, truth));

        Assert.Contains("outside the grid", ex.Message);
    }

    [Fact]
    public void Report_TrueArrangement_EverySeamIsABestBuddyAndCostsZero()
    {
        var (puzzle, truth) = Puzzle();
        var compatibility = EdgeCompatibility.Build(puzzle, new GradientPredictionMetric());

        var report = SolutionReport.Analyze(new PuzzleSolution(puzzle, truth), compatibility, worstCount: 3);

        Assert.Equal(17, report.Seams);   // 3x3 horizontal + 4x2 vertical
        Assert.Equal(17, report.BestBuddySeams);
        Assert.Equal(0, report.TotalCost);
        Assert.Equal(3, report.WorstSeams.Count);
        Assert.Equal(1, report.WorstRank);             // every true neighbour is the cheapest candidate
        Assert.Equal(1.0, report.ShareWithinRank(1));
    }

    [Fact]
    public void Report_SwappedTiles_FlagsTheirSeams()
    {
        var (puzzle, truth) = SyntheticPuzzle.CreateShuffled(new GridSize(5, 4), tileSize: 6, SyntheticPuzzle.WavePicture, shuffleSeed: 4);
        var compatibility = EdgeCompatibility.Build(puzzle, new GradientPredictionMetric());
        var a = new GridPosition(1, 1);
        var b = new GridPosition(3, 2);
        (truth[a], truth[b]) = (truth[b], truth[a]);

        var report = SolutionReport.Analyze(new PuzzleSolution(puzzle, truth), compatibility);

        Assert.True(report.BestBuddySeams < report.Seams);
        Assert.Contains(report.WorstSeams, s => s.First == a || s.Second == a || s.First == b || s.Second == b);
        Assert.True(report.WorstRank > 1);
        Assert.True(report.ShareWithinRank(1) < 1.0);
    }
}
