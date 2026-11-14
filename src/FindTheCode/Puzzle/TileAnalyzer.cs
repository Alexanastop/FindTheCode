using FindTheCode.Puzzle.Models;

namespace FindTheCode.Puzzle;

/// <summary>
/// Turns raw tile pixels into a <see cref="Tile"/>: extracts the four edges and detects which
/// sides are the image's black border. Pure: no I/O.
/// </summary>
/// <param name="maxBlackBrightness">
/// Highest brightness that still counts as border black. The border is pure black (0) but the
/// photo itself has very dark edges (17-30), so this must stay well below that. See
/// docs/step-2-data-exploration.md.
/// </param>
internal sealed class TileAnalyzer
{
    public const int DefaultMaxBlackBrightness = 10;

    private readonly int _maxBlackBrightness;

    public TileAnalyzer(int maxBlackBrightness = DefaultMaxBlackBrightness)
    {
        // Below 0 nothing is black; at 255 everything is.
        ArgumentOutOfRangeException.ThrowIfNegative(maxBlackBrightness);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxBlackBrightness, 254);
        _maxBlackBrightness = maxBlackBrightness;
    }

    public Tile Analyze(int number, TileImage image)
    {
        ArgumentNullException.ThrowIfNull(image);

        var top = new Edge(Side.Top, image.Row(0), image.Row(1));
        var bottom = new Edge(Side.Bottom, image.Row(image.Height - 1), image.Row(image.Height - 2));
        var left = new Edge(Side.Left, image.Column(0), image.Column(1));
        var right = new Edge(Side.Right, image.Column(image.Width - 1), image.Column(image.Width - 2));

        var blackSides = Side.None;
        foreach (var edge in (Edge[])[top, right, bottom, left])
        {
            if (IsBorder(edge))
                blackSides |= edge.Side;
        }

        return new Tile(number, image, top, right, bottom, left, blackSides);
    }

    /// <summary>A side is border only if its whole outer line is black.</summary>
    private bool IsBorder(Edge edge) => edge.Outer.All(pixel => pixel.Brightness <= _maxBlackBrightness);
}
