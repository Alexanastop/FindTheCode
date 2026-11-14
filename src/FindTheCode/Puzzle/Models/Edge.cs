using System.Collections.Immutable;

namespace FindTheCode.Puzzle.Models;

/// <summary>
/// One side of a tile: the outermost line of pixels and the line just inside it (the inner line
/// lets the matcher predict the next pixel across a seam, not just compare colours).
/// </summary>
/// <remarks>
/// Order is left to right for top and bottom edges, and top to bottom for left and right edges,
/// so A.Right lines up index by index with B.Left, and A.Bottom with B.Top.
/// A class, not a record: <see cref="ImmutableArray{T}"/> compares by reference, so record
/// equality would look like value equality without being it.
/// </remarks>
internal sealed class Edge(Side side, ImmutableArray<Rgb> outer, ImmutableArray<Rgb> inner)
{
    public Side Side { get; } = side;
    public ImmutableArray<Rgb> Outer { get; } = outer;
    public ImmutableArray<Rgb> Inner { get; } = inner;
    public int Length => Outer.Length;
}
