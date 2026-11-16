namespace FindTheCode.Tests;

public class CommandLineOptionsTests
{
    [Fact]
    public void Parse_NoArguments_UsesDefaults()
    {
        var options = CommandLineOptions.Parse([]);

        Assert.Equal(
            new CommandLineOptions("tiles", Path.Combine("output", "arrangement.csv"), Path.Combine("output", "solution.png"), CompareMetrics: false),
            options);
    }

    [Fact]
    public void Parse_AllOptionsInAnyOrder()
    {
        var options = CommandLineOptions.Parse(["--image", "105.png", "--compare-metrics", @"D:\tiles", "--output", "out.csv"]);

        Assert.Equal(new CommandLineOptions(@"D:\tiles", "out.csv", "105.png", CompareMetrics: true), options);
    }

    [Fact]
    public void Parse_OutputIsNotPlacedNextToTheTiles()
    {
        // Regression: the arrangement used to go to "<tiles>/..", i.e. D:\ for D:\tiles.
        var options = CommandLineOptions.Parse([@"D:\tiles"]);

        Assert.Equal(CommandLineOptions.DefaultArrangementPath, options.OutputPath);
        Assert.StartsWith(CommandLineOptions.DefaultOutputFolder, options.ImagePath, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--output")]
    [InlineData("--output", "--compare-metrics")]
    [InlineData("--image")]
    [InlineData("--image", "--output", "x.csv")]
    public void Parse_FileOptionWithoutPath_Throws(params string[] args)
    {
        var ex = Assert.Throws<ArgumentException>(() => CommandLineOptions.Parse(args));

        Assert.Contains($"{args[0]} needs a file path", ex.Message);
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
