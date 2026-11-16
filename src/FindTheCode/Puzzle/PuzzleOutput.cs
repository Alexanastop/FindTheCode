using FindTheCode.Puzzle.Infrastructure;

namespace FindTheCode.Puzzle;

/// <summary>Saves what the pipeline produced: the arrangement and the picture.</summary>
internal static class PuzzleOutput
{
    /// <returns>Full paths of the files written, arrangement first.</returns>
    /// <exception cref="IOException">A file or folder can't be written.</exception>
    /// <exception cref="UnauthorizedAccessException">No permission to write there.</exception>
    public static async Task<IReadOnlyList<string>> SaveAsync(
        PuzzleRunResult result, string arrangementPath, string imagePath, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(result);

        var arrangement = Path.GetFullPath(arrangementPath);
        var image = Path.GetFullPath(imagePath);
        await ArrangementCsv.SaveAsync(result.Solution, arrangement, cancellationToken);
        await PngImageFile.SaveAsync(result.Image, image, cancellationToken);
        return [arrangement, image];
    }
}
