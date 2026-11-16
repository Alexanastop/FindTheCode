using System.Globalization;
using FindTheCode.Common;
using FindTheCode.Puzzle.Models;
using FindTheCode.Puzzle.Solving;

namespace FindTheCode.Puzzle.Infrastructure;

/// <summary>
/// The arrangement file format: one line per grid row, tile numbers separated by commas,
/// top-left first.
/// </summary>
internal static class ArrangementCsv
{
    public static void Write(PuzzleSolution solution, TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(solution);
        ArgumentNullException.ThrowIfNull(writer);

        for (var row = 0; row < solution.Grid.Rows; row++)
        {
            var numbers = Enumerable.Range(0, solution.Grid.Columns)
                .Select(column => solution.TileAt(new GridPosition(column, row)).ToString(CultureInfo.InvariantCulture));
            writer.WriteLine(string.Join(',', numbers));
        }
    }

    /// <summary>Saves the arrangement to a file, atomically, creating the folder if needed.</summary>
    public static Task SaveAsync(PuzzleSolution solution, string path, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solution);

        return OutputFile.WriteAtomicallyAsync(path, async (stream, ct) =>
        {
            await using var writer = new StreamWriter(stream, leaveOpen: true);
            Write(solution, writer);
            await writer.FlushAsync(ct);
        }, cancellationToken);
    }

    /// <summary>Reads an arrangement; every row must have the same number of tiles.</summary>
    /// <exception cref="FormatException">The text isn't a rectangular grid of tile numbers.</exception>
    public static Dictionary<GridPosition, int> Read(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        var placement = new Dictionary<GridPosition, int>();
        int? columns = null;
        var row = 0;
        for (var line = reader.ReadLine(); line is not null; line = reader.ReadLine())
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var cells = line.Split(',');
            columns ??= cells.Length;
            if (cells.Length != columns)
                throw new FormatException($"Row {row + 1} has {cells.Length} tiles; expected {columns}.");

            for (var column = 0; column < cells.Length; column++)
            {
                if (!int.TryParse(cells[column].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var number))
                    throw new FormatException($"Row {row + 1}, column {column + 1}: '{cells[column]}' is not a tile number.");
                placement[new GridPosition(column, row)] = number;
            }

            row++;
        }

        return placement;
    }
}
