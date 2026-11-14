namespace FindTheCode.Puzzle.Models;

/// <summary>An opaque colour. The tiles have no transparency, so alpha isn't modelled.</summary>
internal readonly record struct Rgb(byte R, byte G, byte B)
{
    /// <summary>Brightness as the strongest channel (0 = black).</summary>
    public int Brightness => Math.Max(R, Math.Max(G, B));
}
