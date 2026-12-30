namespace ShopApiAggregator.Infrastructure.Http;

/// <summary>Stops requests to a source once our own limit for it is reached.</summary>
/// <param name="source">The name of the source.</param>
/// <param name="limiter">Counts the requests.</param>
internal sealed class RequestLimitHandler(string source, RequestLimiter limiter) : DelegatingHandler
{
    /// <inheritdoc/>
    /// <exception cref="RequestLimitReachedException">The limit is reached.</exception>
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken) =>
        limiter.TryTake(source)
            ? base.SendAsync(request, cancellationToken)
            : throw new RequestLimitReachedException(source);
}
