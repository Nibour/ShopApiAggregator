using ShopApiAggregator.Application.Sources;

namespace ShopApiAggregator.Infrastructure.Sources;

/// <summary>Returns nothing instead of an error when a source is unavailable.</summary>
/// <param name="gateway">Gets the data.</param>
internal sealed class FallbackSourceGateway(ISourceGateway gateway) : ISourceGateway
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
        try
        {
            return await gateway.GetAsync(source, key, lifetime, fetch, cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }
}
