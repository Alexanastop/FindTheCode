namespace FindTheCode.Download.Models;

public sealed record DownloadResult(int Downloaded, int AlreadyCached, IReadOnlyList<TileFailure> Failures)
{
    public bool IsComplete => Failures.Count == 0;
}
