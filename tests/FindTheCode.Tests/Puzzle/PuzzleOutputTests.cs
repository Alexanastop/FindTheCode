using FindTheCode.Puzzle;
using FindTheCode.Puzzle.Infrastructure;
using FindTheCode.Puzzle.Matching;
using FindTheCode.Puzzle.Models;
using FindTheCode.Tests.TestDoubles;
using StbImageSharp;

namespace FindTheCode.Tests.Puzzle;

public sealed class PuzzleOutputTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("FindTheCodeTests").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private static async Task<PuzzleRunResult> SolvedSyntheticPuzzleAsync()
    {
        var grid = new GridSize(5, 4);
        var (images, _) = SyntheticPuzzle.Images(grid, tileSize: 6, SyntheticPuzzle.WavePicture, shuffleSeed: 31);
        var pipeline = new PuzzlePipeline(new TileLoader(new FakeTileImageSource(images), new TileAnalyzer()), new GradientPredictionMetric(), []);
        return await pipeline.RunAsync(grid);
    }

    [Fact]
    public async Task SaveAsync_IntoAMissingFolder_WritesBothFiles()
    {
        // The README example: --output out\arrangement.csv --image out\105.png, with "out" not existing yet.
        var result = await SolvedSyntheticPuzzleAsync();
        var csv = Path.Combine(_directory, "out", "arrangement.csv");
        var png = Path.Combine(_directory, "out", "105.png");

        var saved = await PuzzleOutput.SaveAsync(result, csv, png);

        Assert.Equal([csv, png], saved);
        using (var reader = File.OpenText(csv))
            Assert.Equal(result.Solution.TileAt(new GridPosition(2, 1)), ArrangementCsv.Read(reader)[new GridPosition(2, 1)]);
        var decoded = ImageResult.FromMemory(await File.ReadAllBytesAsync(png), StbImageSharp.ColorComponents.RedGreenBlue);
        Assert.Equal((30, 24), (decoded.Width, decoded.Height));
    }

    [Fact]
    public async Task SaveAsync_ImageOpenInAViewer_FailsAsAnOutputError()
    {
        if (!OperatingSystem.IsWindows())
            return;   // only Windows locks open files

        var result = await SolvedSyntheticPuzzleAsync();
        var png = Path.Combine(_directory, "solution.png");
        await File.WriteAllBytesAsync(png, [1, 2, 3]);
        await using var viewer = new FileStream(png, FileMode.Open, FileAccess.Read, FileShare.None);

        var ex = await Assert.ThrowsAnyAsync<Exception>(() => PuzzleOutput.SaveAsync(result, Path.Combine(_directory, "a.csv"), png));

        Assert.Equal(ExitCode.OutputFailed, AppFailure.From(ex, cancellationRequested: false)?.Code);
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }
}
