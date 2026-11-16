using FindTheCode.Puzzle.Matching;
using FindTheCode.Puzzle.Models;

namespace FindTheCode.Puzzle.Solving;

/// <summary>One seam of a solution: two adjacent tiles and what joining them costs.</summary>
/// <param name="IsBestBuddy">Each tile is the other's cheapest partner across this seam (among all tiles).</param>
/// <param name="Rank">
/// Worse of the two ranks: where the partner stands in each tile's list of candidates for that side
/// (1 = cheapest).
/// </param>
internal sealed record Seam(GridPosition First, GridPosition Second, bool Horizontal, int FirstTile, int SecondTile, long Cost, bool IsBestBuddy, int Rank);

/// <summary>
/// How trustworthy a solution looks, without knowing the answer: the share of seams that are
/// mutual best matches, the most expensive seams (where mistakes usually are), and the worst
/// candidate rank any placed neighbour has (how many candidates per side the solver really needs).
/// </summary>
internal sealed record SolutionReport(IReadOnlyList<Seam> AllSeams, int WorstCount)
{
    public int Seams => AllSeams.Count;
    public int BestBuddySeams => AllSeams.Count(s => s.IsBestBuddy);
    public long TotalCost => AllSeams.Sum(s => s.Cost);
    public int WorstRank => AllSeams.Count == 0 ? 0 : AllSeams.Max(s => s.Rank);
    public double BestBuddyShare => Seams == 0 ? 0 : (double)BestBuddySeams / Seams;

    /// <summary>The most expensive seams, where mistakes usually are.</summary>
    public IReadOnlyList<Seam> WorstSeams => [.. AllSeams.OrderByDescending(s => s.Cost).Take(WorstCount)];

    /// <summary>Share of seams whose partners rank within the top <paramref name="k"/> candidates on both sides.</summary>
    public double ShareWithinRank(int k) => Seams == 0 ? 0 : (double)AllSeams.Count(s => s.Rank <= k) / Seams;

    public static SolutionReport Analyze(PuzzleSolution solution, EdgeCompatibility compatibility, int worstCount = 10)
    {
        ArgumentNullException.ThrowIfNull(solution);
        ArgumentNullException.ThrowIfNull(compatibility);

        var tiles = Enumerable.Range(1, compatibility.Count).ToArray();
        int RankAmong(Func<int, long> cost, long seamCost) => 1 + tiles.Count(t => cost(t) < seamCost);

        var seams = new List<Seam>();
        foreach (var position in solution.Grid.Positions())
        {
            var a = solution.TileAt(position);
            if (solution.Grid.Contains(position.Right))
            {
                var b = solution.TileAt(position.Right);
                var cost = compatibility.Horizontal(a, b);
                var buddy = compatibility.RightPartnersOf(a).Best == b && compatibility.LeftPartnersOf(b).Best == a;
                var rank = Math.Max(RankAmong(x => compatibility.Horizontal(a, x), cost), RankAmong(x => compatibility.Horizontal(x, b), cost));
                seams.Add(new Seam(position, position.Right, true, a, b, cost, buddy, rank));
            }

            if (solution.Grid.Contains(position.Below))
            {
                var b = solution.TileAt(position.Below);
                var cost = compatibility.Vertical(a, b);
                var buddy = compatibility.BelowPartnersOf(a).Best == b && compatibility.AbovePartnersOf(b).Best == a;
                var rank = Math.Max(RankAmong(x => compatibility.Vertical(a, x), cost), RankAmong(x => compatibility.Vertical(x, b), cost));
                seams.Add(new Seam(position, position.Below, false, a, b, cost, buddy, rank));
            }
        }

        return new SolutionReport(seams, worstCount);
    }
}
