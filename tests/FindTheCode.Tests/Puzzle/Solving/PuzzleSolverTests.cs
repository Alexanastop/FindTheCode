using FindTheCode.Puzzle.Matching;
using FindTheCode.Puzzle.Models;
using FindTheCode.Puzzle.Solving;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests.Puzzle.Solving;

public class PuzzleSolverTests
{
    private static void AssertMatchesTruth(PuzzleSolution solution, Dictionary<GridPosition, int> truth)
    {
        var wrong = truth.Where(kv => solution.TileAt(kv.Key) != kv.Value).Select(kv => kv.Key).ToList();
        Assert.True(wrong.Count == 0, $"{wrong.Count} tiles misplaced, e.g. at {string.Join(", ", wrong.Take(5))}");
    }

    [Fact]
    public void Solve_LinearPicture_RecoversTheExactArrangement()
    {
        var (puzzle, truth) = SyntheticPuzzle.CreateShuffled(new GridSize(5, 4), tileSize: 6, SyntheticPuzzle.LinearPicture, shuffleSeed: 1);
        var compatibility = EdgeCompatibility.Build(puzzle, new GradientPredictionMetric());

        var solution = PuzzleSolver.Solve(puzzle, compatibility);

        AssertMatchesTruth(solution, truth);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(42)]
    [InlineData(2026)]
    public void Solve_WavePicture_ShuffledNumbers_RecoversTheExactArrangement(int shuffleSeed)
    {
        var (puzzle, truth) = SyntheticPuzzle.CreateShuffled(new GridSize(10, 7), tileSize: 6, SyntheticPuzzle.WavePicture, shuffleSeed);
        var compatibility = EdgeCompatibility.Build(puzzle, new GradientPredictionMetric());

        var solution = PuzzleSolver.Solve(puzzle, compatibility);

        AssertMatchesTruth(solution, truth);
    }

    [Fact]
    public void Solve_SmallestGrid_PlacesTheFourCorners()
    {
        var (puzzle, truth) = SyntheticPuzzle.CreateShuffled(new GridSize(2, 2), tileSize: 4, SyntheticPuzzle.LinearPicture, shuffleSeed: 3);
        var compatibility = EdgeCompatibility.Build(puzzle, new GradientPredictionMetric());

        var solution = PuzzleSolver.Solve(puzzle, compatibility);

        AssertMatchesTruth(solution, truth);
        Assert.Equal(puzzle.TopLeft.Number, solution.TileAt(new GridPosition(0, 0)));
    }

    [Fact]
    public void TotalCost_TrueArrangementOfLinearPicture_IsZero()
    {
        var (puzzle, truth) = SyntheticPuzzle.CreateShuffled(new GridSize(4, 3), tileSize: 6, SyntheticPuzzle.LinearPicture, shuffleSeed: 5);
        var compatibility = EdgeCompatibility.Build(puzzle, new GradientPredictionMetric());

        Assert.Equal(0, PuzzleSolver.TotalCost(new PuzzleSolution(puzzle, truth), compatibility));
    }

    [Fact]
    public void TotalCost_SwappingTwoInteriorTiles_CostsMore()
    {
        var (puzzle, truth) = SyntheticPuzzle.CreateShuffled(new GridSize(5, 4), tileSize: 6, SyntheticPuzzle.WavePicture, shuffleSeed: 9);
        var compatibility = EdgeCompatibility.Build(puzzle, new GradientPredictionMetric());
        var swapped = new Dictionary<GridPosition, int>(truth)
        {
            [new GridPosition(1, 1)] = truth[new GridPosition(2, 2)],
            [new GridPosition(2, 2)] = truth[new GridPosition(1, 1)],
        };

        Assert.True(
            PuzzleSolver.TotalCost(new PuzzleSolution(puzzle, swapped), compatibility)
            > PuzzleSolver.TotalCost(new PuzzleSolution(puzzle, truth), compatibility));
    }

    [Fact]
    public void Solve_FirstAttemptTooNarrow_RetriesWithMoreCandidates()
    {
        // 0 candidates per side can't join anything; the second attempt (every seam) must solve it.
        var (puzzle, truth) = SyntheticPuzzle.CreateShuffled(new GridSize(5, 4), tileSize: 6, SyntheticPuzzle.WavePicture, shuffleSeed: 8);
        var compatibility = EdgeCompatibility.Build(puzzle, new GradientPredictionMetric());

        var solution = PuzzleSolver.Solve(puzzle, compatibility, [0, puzzle.Tiles.Count - 1]);

        AssertMatchesTruth(solution, truth);
    }

    [Fact]
    public void Solve_NoAttemptSucceeds_ThrowsUnsolvableWithDetails()
    {
        var puzzle = SyntheticPuzzle.Create(new GridSize(4, 3), tileSize: 6, SyntheticPuzzle.LinearPicture);
        var compatibility = EdgeCompatibility.Build(puzzle, new GradientPredictionMetric());

        var ex = Assert.Throws<PuzzleUnsolvableException>(() => PuzzleSolver.Solve(puzzle, compatibility, [0]));

        Assert.Contains("4x3 grid", ex.Message);
        Assert.Contains("0 candidates per side left 12 clusters", ex.Message);
    }

    [Fact]
    public void Solve_NoAttempts_Throws()
    {
        var puzzle = SyntheticPuzzle.Create(new GridSize(2, 2), tileSize: 4, SyntheticPuzzle.LinearPicture);
        var compatibility = EdgeCompatibility.Build(puzzle, new GradientPredictionMetric());

        Assert.Throws<ArgumentException>(() => PuzzleSolver.Solve(puzzle, compatibility, []));
    }

    [Fact]
    public void Solve_Cancelled_Throws()
    {
        var puzzle = SyntheticPuzzle.Create(new GridSize(4, 3), tileSize: 6, SyntheticPuzzle.LinearPicture);
        var compatibility = EdgeCompatibility.Build(puzzle, new GradientPredictionMetric());
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => PuzzleSolver.Solve(puzzle, compatibility, cts.Token));
    }
}
