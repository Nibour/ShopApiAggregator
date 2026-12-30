using ShopApiAggregator.Application.Sources;

namespace ShopApiAggregator.Application.Tests;

/// <summary>A gateway without cache or pause: it always fetches, and returns nothing when that fails.</summary>
internal sealed class FakeGateway : ISourceGateway
{
    public List<(string Source, string Key, TimeSpan Lifetime)> Calls { get; } = [];

    public async Task<T?> GetAsync<T>(
        string source,
        string key,
        TimeSpan lifetime,
        Func<CancellationToken, Task<T>> fetch,
        CancellationToken cancellationToken)
        where T : class
    {
        Calls.Add((source, key, lifetime));

        try
        {
            return await fetch(cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }
}
