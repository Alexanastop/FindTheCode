using System.Net;

namespace FindTheCode.Download.Infrastructure;

/// <summary>
/// Retries transient HTTP failures (network errors, timeouts, 408, 429, 5xx) with
/// exponential backoff. Kept as an HttpClient handler so the tile source stays simple.
/// </summary>
public sealed class RetryHandler(int maxAttempts = 4, TimeSpan? baseDelay = null) : DelegatingHandler
{
    private readonly TimeSpan _baseDelay = baseDelay ?? TimeSpan.FromMilliseconds(500);

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var response = await base.SendAsync(request, cancellationToken);
                if (!IsTransient(response.StatusCode) || attempt == maxAttempts)
                    return response;

                response.Dispose();
            }
            catch (HttpRequestException) when (attempt < maxAttempts)
            {
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested && attempt < maxAttempts)
            {
                // HttpClient timeout (not a user cancellation).
            }

            await Task.Delay(_baseDelay * Math.Pow(2, attempt - 1), cancellationToken);
        }
    }

    private static bool IsTransient(HttpStatusCode status) =>
        status is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests
        || (int)status >= 500;
}
