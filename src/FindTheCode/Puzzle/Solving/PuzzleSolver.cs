using FindTheCode.Puzzle.Matching;
using FindTheCode.Puzzle.Models;

namespace FindTheCode.Puzzle.Solving;

/// <summary>
/// Assembles the puzzle by joining the most confident seams first, anywhere in the image
/// (constrained Kruskal, after Gallagher 2012, "Jigsaw puzzles with pieces of unknown orientation").
/// </summary>
/// <remarks>
/// <para>
/// Every tile starts as its own cluster. Candidate seams are processed from most to least
/// confident; a seam between two clusters merges them unless <see cref="ClusterForest"/> rejects
/// the merge (overlap, larger than the grid, or a black border not on the outer edge). When one
/// cluster holds every tile, it is the solution.
/// </para>
/// <para>
/// Confidence of a seam A→B is how much better it is than A's and B's best alternatives:
/// <c>max(cost(A,B) ÷ cost(A, best other), cost(A,B) ÷ cost(best other, B))</c>, lower is better.
/// It is scale-free, so a clear seam in a busy area and a clear seam in a flat area compare fairly.
/// </para>
/// <para>
/// Why not grow from a corner: the image border is grass, a repetitive texture where seams are
/// least certain, and a region grown from a corner has to decide them first and can't undo a
/// mistake. Here they are decided last. Measured in docs/step-5-placement.md.
/// </para>
/// </remarks>
internal static class PuzzleSolver
{
    /// <summary>
    /// Candidate partners per tile and side on the first, fast attempt.
    /// </summary>
    /// <remarks>
    /// Measured on the solved real puzzle (docs/step-5-placement.md): the true neighbour is the
    /// cheapest candidate for 97.5% of seams, within the top 30 for 99.5%, and 280th at worst
    /// (flat areas). Not every seam has to be a candidate: the clusters only need enough confident
    /// seams to connect every tile, and the remaining seams follow from the geometry. If 30 isn't
    /// enough, <see cref="Solve(TileSet, EdgeCompatibility, CancellationToken)"/> retries with all.
    /// </remarks>
    public const int DefaultCandidatesPerSide = 30;

    /// <summary>
    /// Solves with the best <see cref="DefaultCandidatesPerSide"/> partners per side; if that
    /// isn't enough to connect every tile, retries with every possible seam.
    /// </summary>
    /// <exception cref="PuzzleUnsolvableException">No attempt assembled a single grid.</exception>
    public static PuzzleSolution Solve(TileSet tileSet, EdgeCompatibility compatibility, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tileSet);
        return Solve(tileSet, compatibility, [DefaultCandidatesPerSide, tileSet.Tiles.Count - 1], cancellationToken);
    }

    /// <summary>Tries each candidate limit in order until one assembles the grid.</summary>
    internal static PuzzleSolution Solve(
        TileSet tileSet, EdgeCompatibility compatibility, IReadOnlyList<int> candidateLimits, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tileSet);
        ArgumentNullException.ThrowIfNull(compatibility);
        ArgumentNullException.ThrowIfNull(candidateLimits);
        if (candidateLimits.Count == 0)
            throw new ArgumentException("At least one attempt is needed.", nameof(candidateLimits));

        var attempts = new List<string>();
        foreach (var limit in candidateLimits.Distinct())
        {
            var perSide = Math.Clamp(limit, 0, tileSet.Tiles.Count - 1);
            var (solution, clustersLeft) = TrySolve(tileSet, compatibility, perSide, cancellationToken);
            if (solution is not null)
                return solution;
            attempts.Add($"{perSide} candidates per side left {clustersLeft} clusters");
        }

        throw new PuzzleUnsolvableException(
            $"The tiles couldn't be assembled into a {tileSet.Grid.Columns}x{tileSet.Grid.Rows} grid: {string.Join("; ", attempts)}.");
    }

    /// <summary>Sum of every seam's cost: lower means a better-fitting arrangement.</summary>
    public static long TotalCost(PuzzleSolution solution, EdgeCompatibility compatibility)
    {
        ArgumentNullException.ThrowIfNull(solution);
        ArgumentNullException.ThrowIfNull(compatibility);

        long total = 0;
        foreach (var position in solution.Grid.Positions())
        {
            var tile = solution.TileAt(position);
            if (solution.Grid.Contains(position.Right))
                total += compatibility.Horizontal(tile, solution.TileAt(position.Right));
            if (solution.Grid.Contains(position.Below))
                total += compatibility.Vertical(tile, solution.TileAt(position.Below));
        }

        return total;
    }

    private static (PuzzleSolution? Solution, int ClustersLeft) TrySolve(
        TileSet tileSet, EdgeCompatibility compatibility, int perSide, CancellationToken cancellationToken)
    {
        var clusters = new ClusterForest(tileSet);
        foreach (var seam in CandidateSeams(compatibility, perSide))
        {
            cancellationToken.ThrowIfCancellationRequested();
            clusters.TryJoin(seam.First, seam.Second, seam.Horizontal);
            if (clusters.IsSingleCluster)
                return (new PuzzleSolution(tileSet, clusters.Placement()), 1);
        }

        return clusters.IsSingleCluster
            ? (new PuzzleSolution(tileSet, clusters.Placement()), 1)   // a 1-tile grid can't exist, but stay correct
            : (null, clusters.Count);
    }

    private readonly record struct CandidateSeam(int First, int Second, bool Horizontal, double Confidence);

    /// <summary>The best few partners of every tile on every side, most confident first.</summary>
    private static List<CandidateSeam> CandidateSeams(EdgeCompatibility compatibility, int perSide)
    {
        var numbers = Enumerable.Range(1, compatibility.Count).ToArray();
        var seams = new HashSet<CandidateSeam>();

        foreach (var horizontal in (bool[])[true, false])
        {
            long Cost(int a, int b) => horizontal ? compatibility.Horizontal(a, b) : compatibility.Vertical(a, b);
            PartnerRanking Forward(int a) => horizontal ? compatibility.RightPartnersOf(a) : compatibility.BelowPartnersOf(a);
            PartnerRanking Backward(int b) => horizontal ? compatibility.LeftPartnersOf(b) : compatibility.AbovePartnersOf(b);

            double Confidence(int a, int b)
            {
                var cost = Cost(a, b);
                return Math.Max(
                    Ratio(cost, Forward(a).CostOfBestOtherThan(b)),
                    Ratio(cost, Backward(b).CostOfBestOtherThan(a)));
            }

            foreach (var a in numbers)
            {
                foreach (var b in numbers.Where(b => Cost(a, b) != EdgeCompatibility.Impossible).OrderBy(b => Cost(a, b)).Take(perSide))
                    seams.Add(new CandidateSeam(a, b, horizontal, Confidence(a, b)));
            }

            foreach (var b in numbers)
            {
                foreach (var a in numbers.Where(a => Cost(a, b) != EdgeCompatibility.Impossible).OrderBy(a => Cost(a, b)).Take(perSide))
                    seams.Add(new CandidateSeam(a, b, horizontal, Confidence(a, b)));
            }
        }

        return [.. seams.OrderBy(s => s.Confidence).ThenBy(s => s.First).ThenBy(s => s.Second).ThenBy(s => s.Horizontal)];
    }

    private static double Ratio(long cost, long alternative) =>
        alternative == EdgeCompatibility.Impossible ? 0 : (cost + 1.0) / (alternative + 1.0);
}
