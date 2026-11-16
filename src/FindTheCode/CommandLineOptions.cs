namespace FindTheCode;

/// <summary>Command-line arguments: <c>[tilesDirectory] [--output file] [--image file] [--compare-metrics]</c>.</summary>
internal sealed record CommandLineOptions(string TilesDirectory, string OutputPath, string ImagePath, bool CompareMetrics)
{
    /// <summary>Everything the app produces goes here by default (one folder, one .gitignore rule).</summary>
    public const string DefaultOutputFolder = "output";

    public static readonly string DefaultArrangementPath = Path.Combine(DefaultOutputFolder, "arrangement.csv");
    public static readonly string DefaultImagePath = Path.Combine(DefaultOutputFolder, "solution.png");

    public static string Usage =>
        $"Usage: FindTheCode [tilesDirectory] [--output {DefaultArrangementPath}] [--image {DefaultImagePath}] [--compare-metrics]";

    /// <exception cref="ArgumentException">Unknown option, missing value, or more than one directory.</exception>
    public static CommandLineOptions Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);

        string? tilesDirectory = null;
        var outputPath = DefaultArrangementPath;   // not next to the tiles
        var imagePath = DefaultImagePath;
        var compareMetrics = false;

        for (var i = 0; i < args.Count; i++)
        {
            switch (args[i])
            {
                case "--compare-metrics":
                    compareMetrics = true;
                    break;
                case "--output":
                    outputPath = ValueOf(args, ref i);
                    break;
                case "--image":
                    imagePath = ValueOf(args, ref i);
                    break;
                case var option when option.StartsWith("--", StringComparison.Ordinal):
                    throw new ArgumentException($"Unknown option '{option}'.", nameof(args));
                default:
                    if (tilesDirectory is not null)
                        throw new ArgumentException($"Only one tiles directory is allowed; got '{tilesDirectory}' and '{args[i]}'.", nameof(args));
                    tilesDirectory = args[i];
                    break;
            }
        }

        return new CommandLineOptions(tilesDirectory ?? "tiles", outputPath, imagePath, compareMetrics);
    }

    private static string ValueOf(IReadOnlyList<string> args, ref int i)
    {
        var option = args[i];
        if (i + 1 >= args.Count || args[i + 1].StartsWith("--", StringComparison.Ordinal))
            throw new ArgumentException($"{option} needs a file path.", nameof(args));
        return args[++i];
    }
}
