using FindTheCode.Download.Abstractions;

namespace FindTheCode.Download.Infrastructure;

/// <summary>
/// Reads tiles from a public blob container. Blobs are named "(1).png" ... "(N).png".
/// The container itself can't be listed, so URLs are built from the tile number.
/// </summary>
internal sealed class BlobTileSource(HttpClient httpClient, Uri containerUri) : ITileSource
{
    private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private readonly HttpClient _httpClient = httpClient;
    private readonly Uri _containerUri = EnsureTrailingSlash(containerUri);

    public async Task<byte[]> GetTileAsync(int tileNumber, CancellationToken cancellationToken)
    {
        var tileUri = new Uri(_containerUri, $"({tileNumber}).png");
        var content = await _httpClient.GetByteArrayAsync(tileUri, cancellationToken);

        if (!content.AsSpan().StartsWith(PngSignature))
            throw new InvalidDataException($"Tile {tileNumber} is not a PNG ({content.Length} bytes from {tileUri}).");

        return content;
    }

    private static Uri EnsureTrailingSlash(Uri uri) =>
        uri.AbsoluteUri.EndsWith('/') ? uri : new Uri(uri.AbsoluteUri + "/");
}
