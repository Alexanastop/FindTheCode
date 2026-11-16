namespace FindTheCode.Tests;

public class CommandLineOptionsTests
{
    [Fact]
    public void Parse_NoArguments_UsesDefaults()
    {
        var options = CommandLineOptions.Parse([]);

        Assert.Equal(new CommandLineOptions("tiles", "arrangement.csv", CompareMetrics: false), options);
    }

    [Fact]
    public void Parse_AllOptionsInAnyOrder()
    {
        var options = CommandLineOptions.Parse(["--compare-metrics", @"D:\tiles", "--output", "out.csv"]);

        Assert.Equal(new CommandLineOptions(@"D:\tiles", "out.csv", CompareMetrics: true), options);
    }

    [Fact]
    public void Parse_OutputIsNotPlacedNextToTheTiles()
    {
        // Regression: the arrangement used to go to "<tiles>/..", i.e. D:\ for D:\tiles.
        var options = CommandLineOptions.Parse([@"D:\tiles"]);

        Assert.Equal("arrangement.csv", options.OutputPath);
    }

    [Theory]
    [InlineData("--output")]
    [InlineData("--output", "--compare-metrics")]
    public void Parse_OutputWithoutPath_Throws(params string[] args)
    {
        var ex = Assert.Throws<ArgumentException>(() => CommandLineOptions.Parse(args));

        Assert.Contains("--output needs a file path", ex.Message);
    }

    [Fact]
    public void Parse_UnknownOption_Throws()
    {
        var ex = Assert.Throws<ArgumentException>(() => CommandLineOptions.Parse(["--bogus"]));

        Assert.Contains("Unknown option '--bogus'", ex.Message);
    }

    [Fact]
    public void Parse_TwoDirectories_Throws() =>
        Assert.Throws<ArgumentException>(() => CommandLineOptions.Parse(["a", "b"]));
}
