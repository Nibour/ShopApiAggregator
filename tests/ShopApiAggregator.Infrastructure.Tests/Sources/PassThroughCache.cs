using Microsoft.Extensions.Caching.Hybrid;

namespace ShopApiAggregator.Infrastructure.Tests.Sources;

/// <summary>A cache that keeps nothing.</summary>
/// <remarks>
/// The real cache lets a caller go before the cancelled fetch has ended. With this one, everything the fetch does has
/// happened once the call returns.
/// </remarks>
internal sealed class PassThroughCache : HybridCache
{
    /// <summary>Gets the options of the last call.</summary>
    public HybridCacheEntryOptions? Options { get; private set; }

    public override ValueTask<T> GetOrCreateAsync<TState, T>(
        string key,
        TState state,
        Func<TState, CancellationToken, ValueTask<T>> factory,
        HybridCacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
    {
        Options = options;

        return factory(state, cancellationToken);
    }

    public override ValueTask SetAsync<T>(
        string key,
        T value,
        HybridCacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default) => ValueTask.CompletedTask;

    public override ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default) =>
        ValueTask.CompletedTask;

    public override ValueTask RemoveByTagAsync(string tag, CancellationToken cancellationToken = default) =>
        ValueTask.CompletedTask;
}
