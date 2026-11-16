using System.Diagnostics;
using System.Net;
using FindTheCode.Download.Infrastructure;
using FindTheCode.Tests.TestDoubles;
using static FindTheCode.Tests.TestDoubles.ScriptedHttpHandler;

namespace FindTheCode.Tests.Download.Infrastructure;

public class RetryHandlerTests
{
    private static HttpClient ClientWith(
        ScriptedHttpHandler inner,
        int maxAttempts = 4,
        TimeSpan? baseDelay = null,
        TimeSpan? attemptTimeout = null) =>
        new(new RetryHandler(maxAttempts, baseDelay ?? TimeSpan.Zero, attemptTimeout) { InnerHandler = inner });

    [Theory]
    [InlineData(0)]     // used to retry a 503 forever: "last attempt" was never reached
    [InlineData(-1)]
    public void Constructor_NoAttempts_Throws(int maxAttempts) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new RetryHandler(maxAttempts));

    [Fact]
    public void Constructor_NegativeOrZeroTimings_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RetryHandler(baseDelay: TimeSpan.FromSeconds(-1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RetryHandler(attemptTimeout: TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RetryHandler(maxDelay: TimeSpan.FromSeconds(-1)));
    }

    [Fact]
    public async Task SingleAttempt_TransientStatus_IsReturnedWithoutRetry()
    {
        var inner = new ScriptedHttpHandler(Respond(HttpStatusCode.ServiceUnavailable));

        var response = await ClientWith(inner, maxAttempts: 1).GetAsync(new Uri("https://example.test/x"));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(1, inner.Calls);
    }

    [Fact]
    public async Task TransientStatus_RetriesUntilSuccess()
    {
        var inner = new ScriptedHttpHandler(
            Respond(HttpStatusCode.ServiceUnavailable),
            Respond(HttpStatusCode.TooManyRequests),
            Respond(HttpStatusCode.OK));

        var response = await ClientWith(inner).GetAsync(new Uri("https://example.test/x"));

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

        var response = await ClientWith(inner).GetAsync(new Uri("https://example.test/x"));

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(1, inner.Calls);
    }

    [Fact]
    public async Task StillTransientAfterMaxAttempts_ReturnsLastResponse()
    {
        var inner = new ScriptedHttpHandler(Respond(HttpStatusCode.InternalServerError));

        var response = await ClientWith(inner, maxAttempts: 3).GetAsync(new Uri("https://example.test/x"));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(3, inner.Calls);
    }

    [Fact]
    public async Task NetworkError_IsRetried()
    {
        var inner = new ScriptedHttpHandler(
            Throw(new HttpRequestException("connection reset")),
            Respond(HttpStatusCode.OK));

        var response = await ClientWith(inner).GetAsync(new Uri("https://example.test/x"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, inner.Calls);
    }

    [Fact]
    public async Task NetworkErrorOnLastAttempt_Propagates()
    {
        var inner = new ScriptedHttpHandler(Throw(new HttpRequestException("down")));

        await Assert.ThrowsAsync<HttpRequestException>(
            () => ClientWith(inner, maxAttempts: 2).GetAsync(new Uri("https://example.test/x")));
        Assert.Equal(2, inner.Calls);
    }

    [Fact]
    public async Task AttemptTimesOut_RetriesWithinOverallTimeout()
    {
        // First attempt hangs; its own timeout fires and the second attempt succeeds,
        // well before HttpClient's overall timeout.
        var inner = new ScriptedHttpHandler(Hang(), Respond(HttpStatusCode.OK));
        using var client = ClientWith(inner, attemptTimeout: TimeSpan.FromMilliseconds(100));
        client.Timeout = TimeSpan.FromSeconds(10);

        var response = await client.GetAsync(new Uri("https://example.test/x"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, inner.Calls);
    }

    [Fact]
    public async Task EveryAttemptTimesOut_FailsAfterMaxAttempts()
    {
        var inner = new ScriptedHttpHandler(Hang());
        using var client = ClientWith(inner, maxAttempts: 3, attemptTimeout: TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetAsync(new Uri("https://example.test/x")));
        Assert.Equal(3, inner.Calls);
    }

    [Fact]
    public async Task CallerCancels_StopsImmediatelyWithoutFurtherRetries()
    {
        var inner = new ScriptedHttpHandler(Respond(HttpStatusCode.ServiceUnavailable));
        using var client = ClientWith(inner, baseDelay: TimeSpan.FromSeconds(30));   // long backoff
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        var stopwatch = Stopwatch.StartNew();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.GetAsync(new Uri("https://example.test/x"), cts.Token));

        Assert.Equal(1, inner.Calls);
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(5), $"Took {stopwatch.Elapsed}");
    }

    [Fact]
    public async Task RetryAfterHeader_IsHonoured()
    {
        var inner = new ScriptedHttpHandler(
            Respond(HttpStatusCode.TooManyRequests, retryAfter: TimeSpan.FromSeconds(1)),
            Respond(HttpStatusCode.OK));
        var stopwatch = Stopwatch.StartNew();

        var response = await ClientWith(inner).GetAsync(new Uri("https://example.test/x"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(stopwatch.Elapsed >= TimeSpan.FromMilliseconds(900), $"Retried after only {stopwatch.Elapsed}");
    }
}
