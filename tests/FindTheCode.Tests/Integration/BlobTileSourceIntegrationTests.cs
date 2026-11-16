using FindTheCode.Download.Infrastructure;

namespace FindTheCode.Tests.Integration;

/// <summary>
/// Talks to the real blob container. Excluded from CI with:
/// <c>dotnet test --solution FindTheCode.slnx --filter-not-trait "Category=Integration"</c>.
/// </summary>
[Trait("Category", "Integration")]
public class BlobTileSourceIntegrationTests
{
    private static readonly Uri Container = new("https://inversionrecruitment.blob.core.windows.net/find-the-code/");

    [Theory]
    [InlineData(1)]
    [InlineData(1200)]
    public async Task GetTileAsync_RealContainer_ReturnsPng(int tileNumber)
    {
        using var httpClient = new HttpClient(new RetryHandler { InnerHandler = new SocketsHttpHandler() });
        var sut = new BlobTileSource(httpClient, Container);

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var content = await sut.GetTileAsync(tileNumber, timeout.Token);

        Assert.True(content.Length > 8);
    }
}
