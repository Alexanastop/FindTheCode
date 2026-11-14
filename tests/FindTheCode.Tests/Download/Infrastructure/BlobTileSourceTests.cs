using System.Net;
using FindTheCode.Download;
using FindTheCode.Download.Abstractions;
using FindTheCode.Download.Infrastructure;
using FindTheCode.Download.Models;
using FindTheCode.Tests.TestDoubles;

namespace FindTheCode.Tests.Download.Infrastructure;

public class BlobTileSourceTests
{
    [Theory]
    [InlineData("https://example.test/find-the-code/")]
    [InlineData("https://example.test/find-the-code")]   // missing trailing slash must not drop the container
    public async Task GetTileAsync_BuildsBlobUrlFromTileNumber(string containerUrl)
    {
        var handler = new ScriptedHttpHandler(ScriptedHttpHandler.Respond(HttpStatusCode.OK, TestData.PngFor(5)));
        var sut = new BlobTileSource(new HttpClient(handler), new Uri(containerUrl));

        await sut.GetTileAsync(5, CancellationToken.None);

        Assert.Equal("https://example.test/find-the-code/(5).png", Assert.Single(handler.RequestedUris).AbsoluteUri);
    }

    [Fact]
    public async Task GetTileAsync_ValidPng_ReturnsContent()
    {
        var png = TestData.PngFor(42);
        var handler = new ScriptedHttpHandler(ScriptedHttpHandler.Respond(HttpStatusCode.OK, png));
        var sut = new BlobTileSource(new HttpClient(handler), new Uri("https://example.test/c/"));

        var content = await sut.GetTileAsync(42, CancellationToken.None);

        Assert.Equal(png, content);
    }

    [Fact]
    public async Task GetTileAsync_ResponseIsNotPng_ThrowsInvalidDataException()
    {
        var html = "<html>error</html>"u8.ToArray();
        var handler = new ScriptedHttpHandler(ScriptedHttpHandler.Respond(HttpStatusCode.OK, html));
        var sut = new BlobTileSource(new HttpClient(handler), new Uri("https://example.test/c/"));

        var ex = await Assert.ThrowsAsync<InvalidDataException>(() => sut.GetTileAsync(1, CancellationToken.None));
        Assert.Contains("Tile 1", ex.Message);
    }

    [Fact]
    public async Task GetTileAsync_CallerCancels_PassesTokenToHttpAndThrows()
    {
        var handler = new ScriptedHttpHandler(ScriptedHttpHandler.Hang());
        var sut = new BlobTileSource(new HttpClient(handler), new Uri("https://example.test/c/"));
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sut.GetTileAsync(1, cts.Token));
    }

    [Fact]
    public async Task GetTileAsync_NotFound_ThrowsHttpRequestException()
    {
        var handler = new ScriptedHttpHandler(ScriptedHttpHandler.Respond(HttpStatusCode.NotFound));
        var sut = new BlobTileSource(new HttpClient(handler), new Uri("https://example.test/c/"));

        await Assert.ThrowsAsync<HttpRequestException>(() => sut.GetTileAsync(1, CancellationToken.None));
    }
}
