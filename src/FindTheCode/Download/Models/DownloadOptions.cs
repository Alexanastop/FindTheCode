namespace FindTheCode.Download.Models;

/// <summary>Settings for downloading the puzzle tiles.</summary>
public sealed record DownloadOptions
{
    public required Uri ContainerUri { get; init; }
    public required int TileCount { get; init; }
    public required string OutputDirectory { get; init; }
    public int MaxParallelism { get; init; } = 8;
}
