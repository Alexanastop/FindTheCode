using System.Collections.Immutable;
using FindTheCode.Puzzle.Matching;
using FindTheCode.Puzzle.Models;

namespace FindTheCode.Tests.Puzzle.Matching;

public class EdgeMetricTests
{
    private static ImmutableArray<Rgb> Line(int length, Rgb colour) => [.. Enumerable.Repeat(colour, length)];

    /// <summary>An edge of uniform outer and inner colour.</summary>
    private static Edge EdgeOf(Side side, Rgb outer, Rgb inner, int length = 3) => new(side, Line(length, outer), Line(length, inner));

    private static Rgb Red(byte r) => new(r, 0, 0);

    // Types, not names: a typo or a new metric is a compile error, not a silently wrong test.
    // (A public theory can't take the internal IEdgeMetric itself.)
    public static TheoryData<Type> Metrics => [typeof(ColourDifferenceMetric), typeof(GradientPredictionMetric)];

    private static IEdgeMetric Create(Type metricType) => (IEdgeMetric)Activator.CreateInstance(metricType)!;

    [Theory]
    [MemberData(nameof(Metrics))]
    public void Dissimilarity_EdgesThatCantTouch_Throws(Type metricType)
    {
        var metric = Create(metricType);
        var right = EdgeOf(Side.Right, Red(1), Red(1));

        Assert.Throws<ArgumentException>(() => metric.Dissimilarity(right, EdgeOf(Side.Right, Red(1), Red(1))));
        Assert.Throws<ArgumentException>(() => metric.Dissimilarity(EdgeOf(Side.Left, Red(1), Red(1)), right));   // reversed order
        Assert.Throws<ArgumentException>(() => metric.Dissimilarity(right, EdgeOf(Side.Top, Red(1), Red(1))));
    }

    [Theory]
    [MemberData(nameof(Metrics))]
    public void Dissimilarity_DifferentLengths_Throws(Type metricType) =>
        Assert.Throws<ArgumentException>(() => Create(metricType).Dissimilarity(
            EdgeOf(Side.Bottom, Red(1), Red(1), length: 3), EdgeOf(Side.Top, Red(1), Red(1), length: 4)));

    [Fact]
    public void ColourDifference_IsSumOfSquaredChannelDifferences()
    {
        var a = EdgeOf(Side.Right, new Rgb(10, 0, 0), new Rgb(0, 0, 0));
        var b = EdgeOf(Side.Left, new Rgb(13, 4, 0), new Rgb(0, 0, 0));

        // per pixel: 3² + 4² = 25, three pixels
        Assert.Equal(75, new ColourDifferenceMetric().Dissimilarity(a, b));
    }

    [Fact]
    public void GradientPrediction_SmoothContinuation_IsZero()
    {
        // Red rises by 10 per pixel across the seam: ... 90 | 100 || 110 | 120 ...
        var a = EdgeOf(Side.Right, outer: Red(100), inner: Red(90));
        var b = EdgeOf(Side.Left, outer: Red(110), inner: Red(120));

        Assert.Equal(0, new GradientPredictionMetric().Dissimilarity(a, b));
    }

    [Fact]
    public void GradientPrediction_VerticalSeam_SmoothContinuationIsZero()
    {
        // Green falls by 20 per row across a horizontal seam: ... 140 | 120 || 100 | 80 ...
        var top = new Edge(Side.Bottom, Line(3, new Rgb(0, 120, 0)), Line(3, new Rgb(0, 140, 0)));
        var bottom = new Edge(Side.Top, Line(3, new Rgb(0, 100, 0)), Line(3, new Rgb(0, 80, 0)));

        Assert.Equal(0, new GradientPredictionMetric().Dissimilarity(top, bottom));
    }

    [Fact]
    public void OnAGradient_PredictionPicksTheContinuation_WhileColourDifferencePicksAFlatEdge()
    {
        // This is why the gradient metric exists (see docs/step-4-edge-matching.md).
        var a = EdgeOf(Side.Right, outer: Red(100), inner: Red(90));
        var continuation = EdgeOf(Side.Left, outer: Red(110), inner: Red(120));
        var flat = EdgeOf(Side.Left, outer: Red(100), inner: Red(100));

        var colour = new ColourDifferenceMetric();
        var gradient = new GradientPredictionMetric();

        Assert.True(colour.Dissimilarity(a, flat) < colour.Dissimilarity(a, continuation));        // wrong winner
        Assert.True(gradient.Dissimilarity(a, continuation) < gradient.Dissimilarity(a, flat));    // right winner
    }

    [Fact]
    public void GradientPrediction_PredictionOutsideByteRange_IsNotClamped()
    {
        // A predicts 2*250 - 10 = 490 against 255: 235². B predicts 2*255 - 255 = 255 against 250: 5².
        var a = EdgeOf(Side.Bottom, outer: Red(250), inner: Red(10), length: 1);
        var b = EdgeOf(Side.Top, outer: Red(255), inner: Red(255), length: 1);

        Assert.Equal((235 * 235) + (5 * 5), new GradientPredictionMetric().Dissimilarity(a, b));
    }

    [Theory]
    [MemberData(nameof(Metrics))]
    public void Name_IsSet(Type metricType) => Assert.False(string.IsNullOrWhiteSpace(Create(metricType).Name));
}
