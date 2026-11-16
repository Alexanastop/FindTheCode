using System.Diagnostics;
using FindTheCode.Puzzle.Composing;
using FindTheCode.Puzzle.Matching;
using FindTheCode.Puzzle.Models;
using FindTheCode.Puzzle.Solving;

namespace FindTheCode.Puzzle;

/// <summary>How one edge metric scored on the tiles.</summary>
internal sealed record MetricEvaluation(string MetricName, IReadOnlyList<MatchQuality> Quality, TimeSpan Elapsed);

/// <summary>Everything the pipeline produced, for the caller to print or save.</summary>
internal sealed record PuzzleRunResult(
    TileSet TileSet,
    EdgeCompatibility Compatibility,
    IReadOnlyList<MetricEvaluation> MetricEvaluations,
    PuzzleSolution Solution,
    SolutionReport Report,
    TimeSpan SolveTime,
    ComposedImage Image);

/// <summary>
/// Steps 3–6 in order: load and classify the tiles, build the edge cost table, solve, and
/// compose the picture. Saving files is left to the caller.
/// Keeps <c>Program</c> to wiring and output, and makes the whole flow testable with fakes.
/// </summary>
/// <param name="metric">The metric the solution is built with.</param>
/// <param name="comparisonMetrics">Extra metrics to evaluate for comparison only (e.g. the baseline).</param>
internal sealed class PuzzlePipeline(TileLoader loader, IEdgeMetric metric, IReadOnlyList<IEdgeMetric> comparisonMetrics)
{
    public async Task<PuzzleRunResult> RunAsync(GridSize grid, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(grid);

        var tileSet = await loader.LoadAsync(grid, cancellationToken: cancellationToken);

        var evaluations = new List<MetricEvaluation>();
        foreach (var other in comparisonMetrics)
            evaluations.Add(Evaluate(tileSet, other, cancellationToken).Evaluation);

        var (compatibility, chosen) = Evaluate(tileSet, metric, cancellationToken);
        evaluations.Add(chosen);

        var stopwatch = Stopwatch.StartNew();
        var solution = PuzzleSolver.Solve(tileSet, compatibility, cancellationToken);
        var report = SolutionReport.Analyze(solution, compatibility);
        stopwatch.Stop();

        var image = ImageComposer.Compose(solution);

        return new PuzzleRunResult(tileSet, compatibility, evaluations, solution, report, stopwatch.Elapsed, image);
    }

    private static (EdgeCompatibility Compatibility, MetricEvaluation Evaluation) Evaluate(
        TileSet tileSet, IEdgeMetric metric, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var compatibility = EdgeCompatibility.Build(tileSet, metric, cancellationToken);
        var quality = MatchQualityAnalyzer.Measure(tileSet, compatibility);
        stopwatch.Stop();
        return (compatibility, new MetricEvaluation(metric.Name, quality, stopwatch.Elapsed));
    }
}
