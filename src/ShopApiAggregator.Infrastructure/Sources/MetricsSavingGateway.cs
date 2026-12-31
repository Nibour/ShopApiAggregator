using ShopApiAggregator.Application.Sources;

namespace ShopApiAggregator.Infrastructure.Sources;

/// <summary>Counts how the data of each source was obtained.</summary>
/// <param name="gateway">Gets the data.</param>
/// <param name="metrics">Counts the results.</param>
internal sealed class MetricsSavingGateway(ISourceGateway gateway, SourceMetrics metrics) : ISourceGateway
{
    /// <inheritdoc/>
    /// <remarks>
    /// Data is <c>cached</c> if nothing had to be fetched for this caller. A fetch is counted when it ends, because the
    /// caller who started it may leave while others still wait for the data.
    /// </remarks>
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
            var data = await gateway.GetAsync(source, key, lifetime, FetchAndCountAsync, cancellationToken);

            if (!startedFetch)
            {
                metrics.Count(source, "cached");
            }

            return data;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            metrics.Count(source, "unavailable");

            throw;
        }

        async Task<T> FetchAndCountAsync(CancellationToken token)
        {
            startedFetch = true;
            var data = await fetch(token);
            metrics.Count(source, "fetched");

            return data;
        }
    }
}
