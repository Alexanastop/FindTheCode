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
internal sealed class RetryHandler : DelegatingHandler
{
    private readonly int _maxAttempts;
    private readonly TimeSpan _baseDelay;
    private readonly TimeSpan _attemptTimeout;
    private readonly TimeSpan _maxDelay;

    public RetryHandler(int maxAttempts = 4, TimeSpan? baseDelay = null, TimeSpan? attemptTimeout = null, TimeSpan? maxDelay = null)
    {
        // maxAttempts < 1 would never reach "last attempt" and retry a 503 forever.
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);
        _maxAttempts = maxAttempts;
        _baseDelay = NonNegative(baseDelay ?? TimeSpan.FromMilliseconds(500), nameof(baseDelay));
        _attemptTimeout = attemptTimeout ?? TimeSpan.FromSeconds(10);
        if (_attemptTimeout <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(attemptTimeout), _attemptTimeout, "Must be positive.");
        _maxDelay = NonNegative(maxDelay ?? TimeSpan.FromSeconds(30), nameof(maxDelay));
    }

    private static TimeSpan NonNegative(TimeSpan value, string name) =>
        value >= TimeSpan.Zero ? value : throw new ArgumentOutOfRangeException(name, value, "Can't be negative.");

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
                    if (!IsTransient(response.StatusCode) || attempt == _maxAttempts)
                        return response;

                    retryAfter = RetryAfterOf(response);
                    response.Dispose();
                }
                catch (HttpRequestException) when (attempt < _maxAttempts)
                {
                    // Network error: retry.
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && attempt < _maxAttempts)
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
