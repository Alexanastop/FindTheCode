namespace FindTheCode.Download.Abstractions;

/// <summary>Where tiles come from (e.g. Azure Blob Storage over HTTP).</summary>
internal interface ITileSource
{
    Task<byte[]> GetTileAsync(int tileNumber, CancellationToken cancellationToken);
}
