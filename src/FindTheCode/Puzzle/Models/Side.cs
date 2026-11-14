namespace FindTheCode.Puzzle.Models;

/// <summary>A side of a tile. Flags, so a set of black sides fits in one value.</summary>
[Flags]
internal enum Side
{
    None = 0,
    Top = 1,
    Right = 2,
    Bottom = 4,
    Left = 8,
}
