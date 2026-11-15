using FindTheCode.Puzzle.Matching;
using FindTheCode.Puzzle.Models;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests.Puzzle.Matching;

public class EdgeCompatibilityTests
{
    private static readonly GridSize Grid = new(columns: 4, rows: 3);
    private static readonly TileSet Puzzle = SyntheticPuzzle.Create(Grid, tileSize: 6, SyntheticPuzzle.LinearPicture);

    [Fact]
    public void Build_TrueNeighboursCostZero_WithGradientPrediction()
    {
        var sut = EdgeCompatibility.Build(Puzzle, new GradientPredictionMetric());

        Assert.Equal(0, sut.Horizontal(1, 2));    // tile 2 is right of tile 1
        Assert.Equal(0, sut.Horizontal(6, 7));
        Assert.Equal(0, sut.Vertical(1, 5));      // tile 5 is below tile 1 (4 columns)
        Assert.Equal(0, sut.Vertical(7, 11));
    }

    [Fact]
    public void Build_TrueNeighbourIsTheCheapestCandidate()
    {
        var sut = EdgeCompatibility.Build(Puzzle, new GradientPredictionMetric());

        var bestRightOf6 = Enumerable.Range(1, 12).MinBy(candidate => sut.Horizontal(6, candidate));
        var bestBelow2 = Enumerable.Range(1, 12).MinBy(candidate => sut.Vertical(2, candidate));

        Assert.Equal(7, bestRightOf6);
        Assert.Equal(6, bestBelow2);
    }

    [Fact]
    public void Build_UsesTheGivenMetric()
    {
        var sut = EdgeCompatibility.Build(Puzzle, new ColourDifferenceMetric());
        // Tile 3 right of tile 6: neither facing side is border, so the metric decides.
        var direct = new ColourDifferenceMetric().Dissimilarity(Puzzle.Tiles[5].Right, Puzzle.Tiles[2].Left);

        Assert.Equal("colour difference", sut.MetricName);
        Assert.Equal(direct, sut.Horizontal(6, 3));
    }

    [Fact]
    public void Build_TileNextToItself_IsImpossible()
    {
        var sut = EdgeCompatibility.Build(Puzzle, new GradientPredictionMetric());

        Assert.Equal(EdgeCompatibility.Impossible, sut.Horizontal(5, 5));
        Assert.Equal(EdgeCompatibility.Impossible, sut.Vertical(5, 5));
    }

    [Fact]
    public void Build_BorderFacingPairs_AreImpossible()
    {
        // 4x3 grid numbered row-major: 1..4 top row, 4/8/12 right column, 1/5/9 left column, 9..12 bottom row.
        var sut = EdgeCompatibility.Build(Puzzle, new GradientPredictionMetric());

        Assert.Equal(EdgeCompatibility.Impossible, sut.Horizontal(4, 6));    // 4 has a black right side
        Assert.Equal(EdgeCompatibility.Impossible, sut.Horizontal(6, 5));    // 5 has a black left side
        Assert.Equal(EdgeCompatibility.Impossible, sut.Vertical(10, 6));     // 10 has a black bottom side
        Assert.Equal(EdgeCompatibility.Impossible, sut.Vertical(6, 3));      // 3 has a black top side
        Assert.NotEqual(EdgeCompatibility.Impossible, sut.Horizontal(6, 3)); // 6.Right and 3.Left are both photo
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 13)]
    public void Lookup_TileNumberOutOfRange_Throws(int first, int second)
    {
        var sut = EdgeCompatibility.Build(Puzzle, new GradientPredictionMetric());

        Assert.Throws<ArgumentOutOfRangeException>(() => sut.Horizontal(first, second));
    }

    [Fact]
    public void Build_Cancelled_Throws()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => EdgeCompatibility.Build(Puzzle, new GradientPredictionMetric(), cts.Token));
    }
}
