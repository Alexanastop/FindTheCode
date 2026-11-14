using System.Net;

namespace FindTheCode.Download.Infrastructure;

/// <summary>
/// Retries transient HTTP failures (network errors, per-attempt timeouts, 408, 429, 5xx) with
/// exponential backoff, jitter and support for the <c>Retry-After</c> header.
/// </summary>
/// <remarks>
/// Each attempt has its own timeout; <see cref="HttpClient.Timeout"/> stays the overall limit for
/// all attempts together. The same request message is sent again, so this handler is meant for
/// requests without a body (GET/HEAD), which is all this app sends.
/// </remarks>
internal sealed class RetryHandler(
    int maxAttempts = 4,
    TimeSpan? baseDelay = null,
    TimeSpan? attemptTimeout = null,
    TimeSpan? maxDelay = null) : DelegatingHandler
{
    private readonly TimeSpan _baseDelay = baseDelay ?? TimeSpan.FromMilliseconds(500);
    private readonly TimeSpan _attemptTimeout = attemptTimeout ?? TimeSpan.FromSeconds(10);
    private readonly TimeSpan _maxDelay = maxDelay ?? TimeSpan.FromSeconds(30);

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            TimeSpan? retryAfter = null;

            using (var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                attemptCts.CancelAfter(_attemptTimeout);
                try
                {
                    var response = await base.SendAsync(request, attemptCts.Token);
                    if (!IsTransient(response.StatusCode) || attempt == maxAttempts)
                        return response;

                    retryAfter = RetryAfterOf(response);
                    response.Dispose();
                }
                catch (HttpRequestException) when (attempt < maxAttempts)
                {
                    // Network error: retry.
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && attempt < maxAttempts)
                {
                    // This attempt timed out; the caller didn't cancel: retry.
                }
            }

            await Task.Delay(DelayBeforeRetry(attempt, retryAfter), cancellationToken);
        }
    }

    private TimeSpan DelayBeforeRetry(int attempt, TimeSpan? retryAfter)
    {
        var backoff = _baseDelay * Math.Pow(2, attempt - 1);
        var jittered = backoff * (0.8 + Random.Shared.NextDouble() * 0.4);   // ±20% to avoid retry bursts
        var delay = retryAfter is { } serverDelay && serverDelay > jittered ? serverDelay : jittered;
        return delay < _maxDelay ? delay : _maxDelay;
    }

    private static TimeSpan? RetryAfterOf(HttpResponseMessage response) =>
        response.Headers.RetryAfter switch
        {
            { Delta: { } delta } => delta,
            { Date: { } date } => date - DateTimeOffset.UtcNow,
            _ => null,
        };

    private static bool IsTransient(HttpStatusCode status) =>
        status is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests
        || (int)status >= 500;
}
