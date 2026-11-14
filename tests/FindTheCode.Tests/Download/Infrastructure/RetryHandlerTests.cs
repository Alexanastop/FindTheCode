using System.Net;
using FindTheCode.Download;
using FindTheCode.Download.Abstractions;
using FindTheCode.Download.Infrastructure;
using FindTheCode.Download.Models;
using FindTheCode.Tests.TestDoubles;
using static FindTheCode.Tests.TestDoubles.ScriptedHttpHandler;

namespace FindTheCode.Tests.Download.Infrastructure;

public class RetryHandlerTests
{
    private static HttpClient ClientWith(ScriptedHttpHandler inner, int maxAttempts = 4) =>
        new(new RetryHandler(maxAttempts, baseDelay: TimeSpan.Zero) { InnerHandler = inner });

    [Fact]
    public async Task TransientStatus_RetriesUntilSuccess()
    {
        var inner = new ScriptedHttpHandler(
            Respond(HttpStatusCode.ServiceUnavailable),
            Respond(HttpStatusCode.TooManyRequests),
            Respond(HttpStatusCode.OK));

        var response = await ClientWith(inner).GetAsync("https://example.test/x");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(3, inner.Calls);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.BadRequest)]
    public async Task PermanentStatus_IsNotRetried(HttpStatusCode status)
    {
        var inner = new ScriptedHttpHandler(Respond(status));

        var response = await ClientWith(inner).GetAsync("https://example.test/x");

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(1, inner.Calls);
    }

    [Fact]
    public async Task StillTransientAfterMaxAttempts_ReturnsLastResponse()
    {
        var inner = new ScriptedHttpHandler(Respond(HttpStatusCode.InternalServerError));

        var response = await ClientWith(inner, maxAttempts: 3).GetAsync("https://example.test/x");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(3, inner.Calls);
    }

    [Fact]
    public async Task NetworkError_IsRetried()
    {
        var inner = new ScriptedHttpHandler(
            Throw(new HttpRequestException("connection reset")),
            Respond(HttpStatusCode.OK));

        var response = await ClientWith(inner).GetAsync("https://example.test/x");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, inner.Calls);
    }

    [Fact]
    public async Task NetworkErrorOnLastAttempt_Propagates()
    {
        var inner = new ScriptedHttpHandler(Throw(new HttpRequestException("down")));

        await Assert.ThrowsAsync<HttpRequestException>(() => ClientWith(inner, maxAttempts: 2).GetAsync("https://example.test/x"));
        Assert.Equal(2, inner.Calls);
    }
}
