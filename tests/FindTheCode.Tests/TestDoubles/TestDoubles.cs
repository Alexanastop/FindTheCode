using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using FindTheCode.Download;
using FindTheCode.Download.Abstractions;
using FindTheCode.Download.Infrastructure;
using FindTheCode.Download.Models;

namespace FindTheCode.Tests.TestDoubles;

internal static class TestData
{
    public static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static byte[] PngFor(int tileNumber) => [.. PngSignature, (byte)tileNumber];
}

/// <summary>In-memory source: returns a fake PNG per tile, can fail chosen tiles and tracks concurrency.</summary>
internal sealed class FakeTileSource(params int[] failingTiles) : ITileSource
{
    private readonly HashSet<int> _failingTiles = [.. failingTiles];
    private int _inFlight;
    private int _maxInFlight;

    public ConcurrentBag<int> Requested { get; } = [];
    public TimeSpan Delay { get; init; } = TimeSpan.Zero;
    public IReadOnlySet<int> TimingOutTiles { get; init; } = new HashSet<int>();
    public int MaxConcurrentRequests => _maxInFlight;

    public async Task<byte[]> GetTileAsync(int tileNumber, CancellationToken cancellationToken)
    {
        Requested.Add(tileNumber);
        var inFlight = Interlocked.Increment(ref _inFlight);
        InterlockedMax(ref _maxInFlight, inFlight);
        try
        {
            if (Delay > TimeSpan.Zero)
                await Task.Delay(Delay, cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            if (TimingOutTiles.Contains(tileNumber))
                throw new TaskCanceledException("The request timed out.", new TimeoutException());   // what HttpClient throws on timeout

            return _failingTiles.Contains(tileNumber)
                ? throw new HttpRequestException($"Simulated failure for tile {tileNumber}")
                : TestData.PngFor(tileNumber);
        }
        finally
        {
            Interlocked.Decrement(ref _inFlight);
        }
    }

    private static void InterlockedMax(ref int target, int value)
    {
        int current;
        while (value > (current = Volatile.Read(ref target))
               && Interlocked.CompareExchange(ref target, value, current) != current)
        {
        }
    }
}

internal sealed class InMemoryTileStore : ITileStore
{
    public ConcurrentDictionary<int, byte[]> Tiles { get; } = new();

    public bool Contains(int tileNumber) => Tiles.ContainsKey(tileNumber);

    public Task SaveAsync(int tileNumber, byte[] content, CancellationToken cancellationToken)
    {
        Tiles[tileNumber] = content;
        return Task.CompletedTask;
    }

    public List<int> Removed { get; } = [];

    public void Remove(int tileNumber)
    {
        Tiles.TryRemove(tileNumber, out _);
        Removed.Add(tileNumber);
    }
}

/// <summary>Synchronous IProgress (Progress&lt;T&gt; posts asynchronously, which makes tests flaky).</summary>
internal sealed class RecordingProgress<T> : IProgress<T>
{
    private readonly ConcurrentQueue<T> _reports = new();
    public IReadOnlyCollection<T> Reports => _reports;
    public void Report(T value) => _reports.Enqueue(value);
}

/// <summary>HTTP handler that replays a scripted sequence of responses, exceptions or hangs.</summary>
internal sealed class ScriptedHttpHandler(params Func<CancellationToken, Task<HttpResponseMessage>>[] steps) : HttpMessageHandler
{
    private int _calls;

    public int Calls => _calls;
    public List<Uri> RequestedUris { get; } = [];

    public static Func<CancellationToken, Task<HttpResponseMessage>> Respond(
        HttpStatusCode status, byte[]? body = null, TimeSpan? retryAfter = null) =>
        _ =>
        {
            var response = new HttpResponseMessage(status) { Content = new ByteArrayContent(body ?? []) };
            if (retryAfter is { } delay)
                response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(delay);
            return Task.FromResult(response);
        };

    public static Func<CancellationToken, Task<HttpResponseMessage>> Throw(Exception exception) =>
        _ => Task.FromException<HttpResponseMessage>(exception);

    /// <summary>Never answers; completes only when the request's token is cancelled (simulates a stuck server).</summary>
    public static Func<CancellationToken, Task<HttpResponseMessage>> Hang() =>
        async ct =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            throw new UnreachableException();
        };

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var index = Interlocked.Increment(ref _calls) - 1;
        lock (RequestedUris) RequestedUris.Add(request.RequestUri!);

        var step = steps[Math.Min(index, steps.Length - 1)];   // last step repeats
        return step(cancellationToken);
    }
}
