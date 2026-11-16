using FindTheCode.Download.Models;
using FindTheCode.Puzzle;
using FindTheCode.Puzzle.Models;
using FindTheCode.Puzzle.Solving;

namespace FindTheCode;

/// <summary>Everything the app prints about a run, in one place and testable with a <see cref="StringWriter"/>.</summary>
internal sealed class ConsoleReport(TextWriter output)
{
    public void Download(DownloadResult download)
    {
        ArgumentNullException.ThrowIfNull(download);
        output.WriteLine($"Downloaded: {download.Downloaded}, already cached: {download.AlreadyCached}, failed: {download.Failures.Count}");
        foreach (var failure in download.Failures)
            output.WriteLine($"  Tile {failure.TileNumber}: {failure.Reason}");
    }

    public void Run(PuzzleRunResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        Tiles(result.TileSet);
        Metrics(result.MetricEvaluations);
        Solution(result);
    }

    public void Saved(PuzzleRunResult result, IReadOnlyList<string> paths)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(paths);
        output.WriteLine($"Arrangement saved to {paths[0]}");
        output.WriteLine($"Image ({result.Image.Width}x{result.Image.Height}) saved to {paths[1]}");
    }

    private void Tiles(TileSet tileSet)
    {
        output.WriteLine($"Loaded {tileSet.Tiles.Count} tiles into a {tileSet.Grid.Columns}x{tileSet.Grid.Rows} grid:");
        foreach (var role in Enum.GetValues<TileRole>().Where(r => r != TileRole.Invalid))
            output.WriteLine($"  {role,-18} {tileSet.WithRole(role).Count}");
        output.WriteLine($"Corners: top-left {tileSet.TopLeft.Number}, top-right {tileSet.TopRight.Number}, " +
                         $"bottom-left {tileSet.BottomLeft.Number}, bottom-right {tileSet.BottomRight.Number}");
    }

    private void Metrics(IReadOnlyList<MetricEvaluation> evaluations)
    {
        output.WriteLine("Edge matching (best buddies = mutual best matches; ratio = best / second-best cost, lower is clearer):");
        foreach (var evaluation in evaluations)
        {
            output.WriteLine($"  {evaluation.MetricName} ({evaluation.Elapsed.TotalSeconds:F1}s)");
            foreach (var q in evaluation.Quality)
                output.WriteLine($"    {q.Direction,-10} best buddies {q.BestBuddies}/{q.TruePairs} ({q.BestBuddyShare:P1}), median ratio {q.MedianRatio:F3}, 90th pct {q.P90Ratio:F3}");
        }
    }

    private void Solution(PuzzleRunResult result)
    {
        var report = result.Report;
        output.WriteLine($"Solved in {result.SolveTime.TotalSeconds:F1}s: {report.BestBuddySeams}/{report.Seams} seams are mutual best matches " +
                         $"({report.BestBuddyShare:P1}), total cost {report.TotalCost:N0}.");
        output.WriteLine($"  Neighbour rank among candidates: 1st {report.ShareWithinRank(1):P1}, top 3 {report.ShareWithinRank(3):P1}, " +
                         $"top {PuzzleSolver.DefaultCandidatesPerSide} {report.ShareWithinRank(PuzzleSolver.DefaultCandidatesPerSide):P1}, worst {report.WorstRank}.");
        output.WriteLine("  Most expensive seams (where mistakes usually are):");
        foreach (var seam in report.WorstSeams.Take(5))
            output.WriteLine($"    {seam.FirstTile} {(seam.Horizontal ? "->" : "v ")} {seam.SecondTile} at {seam.First}: cost {seam.Cost:N0}, rank {seam.Rank}{(seam.IsBestBuddy ? "" : "  (not a best buddy)")}");
    }
}
