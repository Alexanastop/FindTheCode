namespace FindTheCode.Download.Abstractions;

/// <summary>Where downloaded tiles are kept (local cache).</summary>
internal interface ITileStore
{
    bool Contains(int tileNumber);
    Task SaveAsync(int tileNumber, byte[] content, CancellationToken cancellationToken);
}
