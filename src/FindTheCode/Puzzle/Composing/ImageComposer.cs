using FindTheCode.Puzzle.Models;
using FindTheCode.Puzzle.Solving;

namespace FindTheCode.Puzzle.Composing;

/// <summary>Stitches the tiles of a solution into one picture. Pure: no I/O.</summary>
internal static class ImageComposer
{
    public static ComposedImage Compose(PuzzleSolution solution)
    {
        ArgumentNullException.ThrowIfNull(solution);

        var tileSet = solution.TileSet;
        int tileWidth = tileSet.TileWidth, tileHeight = tileSet.TileHeight;   // one size for all, guaranteed by TileSet
        int width = solution.Grid.Columns * tileWidth, height = solution.Grid.Rows * tileHeight;
        var rgb = new byte[width * height * 3];

        foreach (var position in solution.Grid.Positions())
        {
            var image = tileSet.Tiles[solution.TileAt(position) - 1].Image;   // tiles are ordered by number 1..N
            int left = position.Column * tileWidth, top = position.Row * tileHeight;

            for (var y = 0; y < tileHeight; y++)
            {
                var offset = (((top + y) * width) + left) * 3;
                for (var x = 0; x < tileWidth; x++, offset += 3)
                {
                    var pixel = image[x, y];
                    rgb[offset] = pixel.R;
                    rgb[offset + 1] = pixel.G;
                    rgb[offset + 2] = pixel.B;
                }
            }
        }

        return new ComposedImage(width, height, rgb);
    }
}
