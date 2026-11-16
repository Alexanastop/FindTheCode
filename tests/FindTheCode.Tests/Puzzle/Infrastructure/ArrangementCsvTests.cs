using FindTheCode.Puzzle.Infrastructure;
using FindTheCode.Puzzle.Models;
using FindTheCode.Puzzle.Solving;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests.Puzzle.Infrastructure;

public class ArrangementCsvTests
{
    [Fact]
    public void Write_OneLinePerRow_TopLeftFirst()
    {
        var (puzzle, truth) = SyntheticPuzzle.CreateShuffled(new GridSize(3, 2), tileSize: 4, SyntheticPuzzle.LinearPicture, shuffleSeed: 6);
        using var writer = new StringWriter();

        ArrangementCsv.Write(new PuzzleSolution(puzzle, truth), writer);

        var lines = writer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length);
        Assert.Equal($"{truth[new(0, 0)]},{truth[new(1, 0)]},{truth[new(2, 0)]}", lines[0]);
    }

    [Fact]
    public void WriteThenRead_RoundTrips()
    {
        var (puzzle, truth) = SyntheticPuzzle.CreateShuffled(new GridSize(4, 3), tileSize: 4, SyntheticPuzzle.LinearPicture, shuffleSeed: 2);
        using var writer = new StringWriter();
        ArrangementCsv.Write(new PuzzleSolution(puzzle, truth), writer);

        var read = ArrangementCsv.Read(new StringReader(writer.ToString()));

        Assert.Equal(truth.OrderBy(kv => kv.Key.Row).ThenBy(kv => kv.Key.Column), read.OrderBy(kv => kv.Key.Row).ThenBy(kv => kv.Key.Column));
    }

    [Fact]
    public async Task SaveAsync_CreatesTheFolderAndRoundTrips()
    {
        var (puzzle, truth) = SyntheticPuzzle.CreateShuffled(new GridSize(3, 2), tileSize: 4, SyntheticPuzzle.LinearPicture, shuffleSeed: 13);
        var folder = Directory.CreateTempSubdirectory("FindTheCodeTests").FullName;
        try
        {
            var path = Path.Combine(folder, "missing", "arrangement.csv");

            await ArrangementCsv.SaveAsync(new PuzzleSolution(puzzle, truth), path);

            using var reader = File.OpenText(path);
            Assert.Equal(truth.Count, ArrangementCsv.Read(reader).Count);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Read_SkipsBlankLinesAndSpaces()
    {
        var read = ArrangementCsv.Read(new StringReader("1, 2\n\n3,4\n"));

        Assert.Equal(4, read[new GridPosition(1, 1)]);
        Assert.Equal(4, read.Count);
    }

    [Fact]
    public void Read_RaggedRows_Throws()
    {
        var ex = Assert.Throws<FormatException>(() => ArrangementCsv.Read(new StringReader("1,2\n3\n")));

        Assert.Contains("Row 2 has 1 tiles; expected 2", ex.Message);
    }

    [Theory]
    [InlineData("1,x")]
    [InlineData("1,-2")]
    [InlineData("1,")]
    public void Read_NotATileNumber_Throws(string line) =>
        Assert.Throws<FormatException>(() => ArrangementCsv.Read(new StringReader(line)));
}
