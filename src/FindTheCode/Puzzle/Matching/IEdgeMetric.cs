using FindTheCode.Puzzle.Models;

namespace FindTheCode.Puzzle.Matching;

/// <summary>
/// How badly two edges fit together: 0 is a perfect seam, larger is worse.
/// </summary>
/// <remarks>
/// Called with the edges that would touch: (A.Right, B.Left) when B is placed right of A, or
/// (A.Bottom, B.Top) when B is placed below A. Implementations are pure and thread-safe.
/// </remarks>
internal interface IEdgeMetric
{
    string Name { get; }

    long Dissimilarity(Edge first, Edge second);
}
