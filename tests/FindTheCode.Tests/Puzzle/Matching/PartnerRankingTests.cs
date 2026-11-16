using FindTheCode.Puzzle.Matching;
using FindTheCode.Puzzle.Models;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests.Puzzle.Matching;

public class PartnerRankingTests
{
    [Fact]
    public void Of_FindsBestAndRunnerUp()
    {
        var costs = new Dictionary<int, long> { [1] = 50, [2] = 10, [3] = 30, [4] = 20 };

        var ranking = PartnerRanking.Of(costs.Keys, t => costs[t]);

        Assert.Equal(new PartnerRanking(2, 10, 20), ranking);
    }

    [Fact]
    public void CostOfBestOtherThan_SkipsTheGivenTile()
    {
        var ranking = new PartnerRanking(Best: 2, BestCost: 10, SecondCost: 20);

        Assert.Equal(20, ranking.CostOfBestOtherThan(2));   // 2 is the best, so "other" is the runner-up
        Assert.Equal(10, ranking.CostOfBestOtherThan(7));
    }

    [Fact]
    public void Of_AllImpossible_HasNoBest()
    {
        var ranking = PartnerRanking.Of([1, 2], _ => EdgeCompatibility.Impossible);

        Assert.Equal(0, ranking.Best);
        Assert.Equal(EdgeCompatibility.Impossible, ranking.SecondCost);
    }

    [Fact]
    public void EdgeCompatibility_PrecomputedPartners_AreTheTrueNeighbours()
    {
        // 4x3 linear picture, numbered row-major: true seams cost 0.
        var puzzle = SyntheticPuzzle.Create(new GridSize(4, 3), tileSize: 6, SyntheticPuzzle.LinearPicture);
        var sut = EdgeCompatibility.Build(puzzle, new GradientPredictionMetric());

        Assert.Equal(7, sut.RightPartnersOf(6).Best);
        Assert.Equal(5, sut.LeftPartnersOf(6).Best);
        Assert.Equal(10, sut.BelowPartnersOf(6).Best);
        Assert.Equal(2, sut.AbovePartnersOf(6).Best);
        Assert.Equal(0, sut.RightPartnersOf(6).BestCost);
        Assert.Equal(12, sut.Count);
    }

    [Fact]
    public void EdgeCompatibility_PartnersOfUnknownTile_Throws()
    {
        var puzzle = SyntheticPuzzle.Create(new GridSize(2, 2), tileSize: 4, SyntheticPuzzle.LinearPicture);
        var sut = EdgeCompatibility.Build(puzzle, new GradientPredictionMetric());

        Assert.Throws<ArgumentOutOfRangeException>(() => sut.RightPartnersOf(5));
    }
}
