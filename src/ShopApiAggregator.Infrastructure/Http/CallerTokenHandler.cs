namespace ShopApiAggregator.Infrastructure.Http;

/// <summary>Remembers the caller's cancellation token on the request.</summary>
/// <remarks>
/// The timeouts replace the token on its way through the handlers. An inner handler that sees a cancelled token
/// couldn't tell a timeout, which is the source's fault, from a caller who left.
/// </remarks>
internal sealed class CallerTokenHandler : DelegatingHandler
{
    /// <summary>Where the token is stored on the request.</summary>
    private static readonly HttpRequestOptionsKey<CancellationToken> CallerToken = new("CallerToken");

    /// <summary>Checks whether the caller no longer waits for the answer.</summary>
    /// <param name="request">The request.</param>
    /// <returns><see langword="true"/> if the caller cancelled the request.</returns>
    public static bool HasCallerLeft(HttpRequestMessage request) =>
        request.Options.TryGetValue(CallerToken, out var token) && token.IsCancellationRequested;

    /// <inheritdoc/>
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Options.Set(CallerToken, cancellationToken);

        return base.SendAsync(request, cancellationToken);
    }
}
