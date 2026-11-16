namespace FindTheCode.Download.Models;

/// <summary>Settings for downloading the puzzle tiles. Invalid values fail fast at construction.</summary>
internal sealed record DownloadOptions
{
    public required Uri ContainerUri
    {
        get;
        init => field = value is { IsAbsoluteUri: true }
            ? value
            : throw new ArgumentException("Container URI must be absolute.", nameof(ContainerUri));
    }

    public required int TileCount
    {
        get;
        init => field = value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(TileCount), value, "Must be positive.");
    }

    public required string OutputDirectory
    {
        get;
        init => field = !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new ArgumentException("Output directory is required.", nameof(OutputDirectory));
    }

    public int MaxParallelism
    {
        get;
        init => field = value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(MaxParallelism), value, "Must be positive.");
    } = 8;
}
