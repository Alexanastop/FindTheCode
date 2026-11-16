namespace FindTheCode.Download.Abstractions;

/// <summary>Where downloaded tiles are kept (local cache).</summary>
internal interface ITileStore
{
    bool Contains(int tileNumber);
    Task SaveAsync(int tileNumber, byte[] content, CancellationToken cancellationToken);

    /// <summary>Drops a cached tile (e.g. found corrupt) so the next download fetches it again.</summary>
    void Remove(int tileNumber);
}
