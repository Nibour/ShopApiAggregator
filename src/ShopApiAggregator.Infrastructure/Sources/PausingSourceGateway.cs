using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly.RateLimiting;
using Refit;
using ShopApiAggregator.Application.Logging;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Infrastructure.Http;

namespace ShopApiAggregator.Infrastructure.Sources;

/// <summary>Leaves a source alone for a while after it failed.</summary>
/// <param name="gateway">Calls the source.</param>
/// <param name="settings">Contains the default and the longest pause.</param>
/// <param name="time">The clock.</param>
/// <param name="logger">Logs failures.</param>
internal sealed class PausingSourceGateway(
    ISourceGateway gateway,
    IOptions<HttpSettings> settings,
    TimeProvider time,
    ILogger<PausingSourceGateway> logger) : ISourceGateway
{
    /// <summary>When the last pause of each source ends.</summary>
    private readonly ConcurrentDictionary<string, DateTimeOffset> pauseEnds = new();

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">The source is paused.</exception>
    /// <remarks>
    /// The source decides the length of the pause with its <c>Retry-After</c> header, up to a limit. Zero and dates in
    /// the past are ignored, because they would mean calling a failing source at once. A longer pause that is already
    /// running stays. Neither our own request limit nor callers who left are the source's fault, so they start no pause.
    /// </remarks>
    public async Task<T?> GetAsync<T>(
        string source,
        string key,
        TimeSpan lifetime,
        Func<CancellationToken, Task<T>> fetch,
        CancellationToken cancellationToken)
        where T : class
    {
        if (pauseEnds.TryGetValue(source, out var pauseEnd) && time.GetUtcNow() < pauseEnd)
        {
            throw new InvalidOperationException($"{source} is paused.");
        }

        try
        {
            return await gateway.GetAsync(source, key, lifetime, fetch, cancellationToken);
        }
        catch (Exception exception) when (
            !cancellationToken.IsCancellationRequested
            && exception.GetBaseException() is not RateLimiterRejectedException)
        {
            var now = time.GetUtcNow();
            var retryAfter = (exception as ApiException)?.Headers.RetryAfter;
            var asked = retryAfter?.Delta ?? retryAfter?.Date - now;
            var length = asked > TimeSpan.Zero ? asked.Value : settings.Value.DefaultPause;
            var newEnd = now + (length < settings.Value.MaxPause ? length : settings.Value.MaxPause);

            pauseEnd = pauseEnds.AddOrUpdate(source, newEnd, (_, current) => current > newEnd ? current : newEnd);
            logger.LogSourceFailed(source, pauseEnd - now, exception);

            throw;
        }
    }
}
