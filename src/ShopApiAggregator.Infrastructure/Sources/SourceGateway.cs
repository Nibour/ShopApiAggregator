using ShopApiAggregator.Application.Sources;

namespace ShopApiAggregator.Infrastructure.Sources;

/// <summary>Calls the source. The other gateways decorate this one.</summary>
internal sealed class SourceGateway : ISourceGateway
{
    /// <inheritdoc/>
    public async Task<T?> GetAsync<T>(
        string source,
        string key,
        TimeSpan lifetime,
        Func<CancellationToken, Task<T>> fetch,
        CancellationToken cancellationToken)
        where T : class =>
        await fetch(cancellationToken);
}
