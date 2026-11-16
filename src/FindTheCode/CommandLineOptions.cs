namespace FindTheCode;

/// <summary>Command-line arguments: <c>[tilesDirectory] [--output file] [--compare-metrics]</c>.</summary>
internal sealed record CommandLineOptions(string TilesDirectory, string OutputPath, bool CompareMetrics)
{
    public const string Usage = "Usage: FindTheCode [tilesDirectory] [--output arrangement.csv] [--compare-metrics]";

    /// <exception cref="ArgumentException">Unknown option, missing value, or more than one directory.</exception>
    public static CommandLineOptions Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);

        string? tilesDirectory = null;
        var outputPath = "arrangement.csv";   // current directory, not next to the tiles
        var compareMetrics = false;

        for (var i = 0; i < args.Count; i++)
        {
            switch (args[i])
            {
                case "--compare-metrics":
                    compareMetrics = true;
                    break;
                case "--output":
                    if (i + 1 >= args.Count || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                        throw new ArgumentException("--output needs a file path.", nameof(args));
                    outputPath = args[++i];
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

        return new CommandLineOptions(tilesDirectory ?? "tiles", outputPath, compareMetrics);
    }
}
