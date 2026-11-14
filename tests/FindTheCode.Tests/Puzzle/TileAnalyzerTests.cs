using FindTheCode.Puzzle;
using FindTheCode.Puzzle.Models;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests.Puzzle;

public class TileAnalyzerTests
{
    private readonly TileAnalyzer _sut = new();

    [Fact]
    public void Analyze_ExtractsOuterAndInnerLinesInMatchingOrder()
    {
        var image = TileImages.Gradient(4, 3);

        var tile = _sut.Analyze(7, image);

        Assert.Equal(7, tile.Number);
        Assert.Equal<Rgb>(image.Row(0), tile.Top.Outer);
        Assert.Equal<Rgb>(image.Row(1), tile.Top.Inner);
        Assert.Equal<Rgb>(image.Row(2), tile.Bottom.Outer);
        Assert.Equal<Rgb>(image.Row(1), tile.Bottom.Inner);
        Assert.Equal<Rgb>(image.Column(0), tile.Left.Outer);
        Assert.Equal<Rgb>(image.Column(1), tile.Left.Inner);
        Assert.Equal<Rgb>(image.Column(3), tile.Right.Outer);
        Assert.Equal<Rgb>(image.Column(2), tile.Right.Inner);
        Assert.Same(tile.Right, tile.EdgeAt(Side.Right));
    }

    [Theory]
    [InlineData((int)(Side.None), (int)TileRole.Interior)]
    [InlineData((int)(Side.Top), (int)TileRole.TopEdge)]
    [InlineData((int)(Side.Right), (int)TileRole.RightEdge)]
    [InlineData((int)(Side.Bottom), (int)TileRole.BottomEdge)]
    [InlineData((int)(Side.Left), (int)TileRole.LeftEdge)]
    [InlineData((int)(Side.Top | Side.Left), (int)TileRole.TopLeftCorner)]
    [InlineData((int)(Side.Top | Side.Right), (int)TileRole.TopRightCorner)]
    [InlineData((int)(Side.Bottom | Side.Left), (int)TileRole.BottomLeftCorner)]
    [InlineData((int)(Side.Bottom | Side.Right), (int)TileRole.BottomRightCorner)]
    public void Analyze_BlackOuterLines_DetermineRole(int blackSidesValue, int expectedValue)   // ints: a public theory can't take internal enums
    {
        var (blackSides, expected) = ((Side)blackSidesValue, (TileRole)expectedValue);
        var tile = _sut.Analyze(1, TileImages.Filled(5, 5, TileImages.Grey, blackSides));

        Assert.Equal(blackSides, tile.BlackSides);
        Assert.Equal(expected, tile.Role);
    }

    [Theory]
    [InlineData((int)(Side.Top | Side.Bottom))]
    [InlineData((int)(Side.Left | Side.Right))]
    [InlineData((int)(Side.Top | Side.Left | Side.Right))]
    public void Analyze_ImpossibleBorderCombination_IsInvalid(int blackSides) =>
        Assert.Equal(TileRole.Invalid, _sut.Analyze(1, TileImages.Filled(5, 5, TileImages.Grey, (Side)blackSides)).Role);

    [Fact]
    public void Analyze_VeryDarkButNotBlackEdge_IsNotBorder()
    {
        // The photo has edges with brightness 17-30; they must not be mistaken for the border (step 2 finding).
        var darkPhotoEdge = new Rgb(20, 18, 17);

        var tile = _sut.Analyze(1, TileImages.Filled(5, 5, TileImages.Grey, Side.Top, borderColour: darkPhotoEdge));

        Assert.Equal(TileRole.Interior, tile.Role);
    }

    [Fact]
    public void Analyze_NearBlackWithinThreshold_IsBorder()
    {
        var tile = _sut.Analyze(1, TileImages.Filled(5, 5, TileImages.Grey, Side.Left, borderColour: new Rgb(3, 2, 1)));

        Assert.Equal(TileRole.LeftEdge, tile.Role);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(255)]
    public void Constructor_ThresholdOutOfRange_Throws(int maxBlackBrightness) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new TileAnalyzer(maxBlackBrightness));

    [Theory]
    [InlineData(0, false)]    // strict: only pure black counts
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(30, true)]    // too loose for the real photo, but must be honoured
    public void Analyze_CustomThreshold_IsRespected(int maxBlackBrightness, bool expectBorder)
    {
        var sut = new TileAnalyzer(maxBlackBrightness);
        var image = TileImages.Filled(5, 5, TileImages.Grey, Side.Top, borderColour: new Rgb(5, 3, 0));   // brightness 5

        var tile = sut.Analyze(1, image);

        Assert.Equal(expectBorder ? TileRole.TopEdge : TileRole.Interior, tile.Role);
    }

    [Fact]
    public void Analyze_OneNonBlackPixelOnTheLine_IsNotBorder()
    {
        // Top line black except pixel (2, 0): a dark photo edge, not the 1px border.
        var bordered = TileImages.Filled(5, 5, TileImages.Grey, Side.Top);
        var withGap = new TileImage(5, 5, [.. Enumerable.Range(0, 25).Select(i => i == 2 ? TileImages.Grey : bordered[i % 5, i / 5])]);

        Assert.Equal(TileRole.Interior, _sut.Analyze(1, withGap).Role);
    }
}
