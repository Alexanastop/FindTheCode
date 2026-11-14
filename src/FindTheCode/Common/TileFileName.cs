namespace FindTheCode.Common;

/// <summary>Single source of truth for how a tile is named on disk.</summary>
internal static class TileFileName
{
    public static string For(int tileNumber) => $"{tileNumber}.png";
}
