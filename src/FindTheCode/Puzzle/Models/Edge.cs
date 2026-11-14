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
internal sealed class Edge
{
    public Edge(Side side, ImmutableArray<Rgb> outer, ImmutableArray<Rgb> inner)
    {
        if (side is not (Side.Top or Side.Right or Side.Bottom or Side.Left))
            throw new ArgumentOutOfRangeException(nameof(side), side, "An edge belongs to exactly one side.");
        if (outer.IsDefaultOrEmpty)
            throw new ArgumentException("An edge needs at least one pixel.", nameof(outer));
        if (inner.Length != outer.Length)
            throw new ArgumentException($"Inner line has {inner.Length} pixels, outer has {outer.Length}.", nameof(inner));

        Side = side;
        Outer = outer;
        Inner = inner;
    }

    public Side Side { get; }
    public ImmutableArray<Rgb> Outer { get; }
    public ImmutableArray<Rgb> Inner { get; }
    public int Length => Outer.Length;
}
