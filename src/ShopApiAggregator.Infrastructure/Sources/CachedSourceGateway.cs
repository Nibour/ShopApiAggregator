using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using Refit;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Infrastructure.Http;
using ShopApiAggregator.Infrastructure.Logging;

namespace ShopApiAggregator.Infrastructure.Sources;

/// <summary>Gets data from the cache, or else from its source unless that is paused.</summary>
/// <param name="cache">The cache, which also merges identical calls made at the same time.</param>
/// <param name="pause">Knows which sources to leave alone.</param>
/// <param name="metrics">Counts the results.</param>
/// <param name="logger">Logs failures.</param>
internal sealed class CachedSourceGateway(
    HybridCache cache, SourcePause pause, SourceMetrics metrics, ILogger<CachedSourceGateway> logger) : ISourceGateway
{
    /// <inheritdoc/>
    public async Task<T?> GetAsync<T>(
        string source,
        string key,
        TimeSpan lifetime,
        Func<CancellationToken, Task<T>> fetch,
        CancellationToken cancellationToken)
        where T : class
    {
        var startedFetch = false;

        try
        {
            var cached = await cache.GetOrCreateAsync(
                $"{source}:{key}",
                async token =>
                {
                    startedFetch = true;

                    return await FetchAsync(source, fetch, token);
                },
                new HybridCacheEntryOptions { Expiration = lifetime, LocalCacheExpiration = lifetime },
                cancellationToken: cancellationToken);

            if (!startedFetch)
            {
                metrics.Count(source, SourceOutcome.Cached);
            }

            return cached.Value;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            metrics.Count(source, SourceOutcome.Unavailable);

            return null;
        }
    }

    /// <summary>Finds an exception of a certain type, also when it is wrapped in another one.</summary>
    /// <typeparam name="T">The type to look for.</typeparam>
    /// <param name="exception">The exception to search.</param>
    /// <returns>The exception found, or <see langword="null"/>.</returns>
    /// <remarks>Refit wraps some exceptions in its own.</remarks>
    private static T? Find<T>(Exception? exception)
        where T : Exception
    {
        while (exception is not (null or T))
        {
            exception = exception.InnerException;
        }

        return exception as T;
    }

    /// <summary>Calls the source, and pauses it if it fails.</summary>
    /// <typeparam name="T">The type of the data.</typeparam>
    /// <param name="source">The name of the source.</param>
    /// <param name="fetch">Gets the data from the source.</param>
    /// <param name="cancellationToken">Cancelled when no caller waits for the data any more.</param>
    /// <returns>The data.</returns>
    /// <exception cref="SourcePausedException">The source is paused.</exception>
    /// <remarks>
    /// The cache runs this once for all callers waiting for the same data, so they also fail and pause only once.
    /// Neither our own request limit nor callers who left are the source's fault, so they start no pause.
    /// A fetch is counted here, because the caller who started it may leave while others still wait for the data.
    /// </remarks>
    private async Task<CachedValue<T>> FetchAsync<T>(
        string source, Func<CancellationToken, Task<T>> fetch, CancellationToken cancellationToken)
    {
        if (pause.IsPaused(source))
        {
            throw new SourcePausedException(source);
        }

        try
        {
            var value = new CachedValue<T>(await fetch(cancellationToken));
            metrics.Count(source, SourceOutcome.Fetched);

            return value;
        }
        catch (Exception exception) when (
            !cancellationToken.IsCancellationRequested && Find<RequestLimitReachedException>(exception) is null)
        {
            var length = pause.Pause(source, Find<ApiException>(exception)?.Headers.RetryAfter);
            logger.LogSourceFailed(source, length, exception);

            throw;
        }
    }
}
