using Microsoft.Extensions.Caching.Hybrid;
using ShopApiAggregator.Application.Sources;

namespace ShopApiAggregator.Infrastructure.Sources;

/// <summary>Reuses recent answers, and merges identical calls made at the same time.</summary>
/// <param name="gateway">Gets the data that isn't in the cache.</param>
/// <param name="cache">The cache.</param>
internal sealed class CachedSourceGateway(ISourceGateway gateway, HybridCache cache) : ISourceGateway
{
    /// <inheritdoc/>
    /// <remarks>
    /// The cache also keeps <see langword="null"/>. A failure must therefore reach it as an exception, which it never
    /// keeps.
    /// </remarks>
    public async Task<T?> GetAsync<T>(
        string source,
        string key,
        TimeSpan lifetime,
        Func<CancellationToken, Task<T>> fetch,
        CancellationToken cancellationToken)
        where T : class =>
        await cache.GetOrCreateAsync(
            $"{source}:{key}",
            async token => await gateway.GetAsync(source, key, lifetime, fetch, token),
            new HybridCacheEntryOptions { Expiration = lifetime, LocalCacheExpiration = lifetime },
            cancellationToken: cancellationToken);
}
