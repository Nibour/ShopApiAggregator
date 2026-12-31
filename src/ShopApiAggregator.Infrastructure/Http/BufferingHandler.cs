namespace ShopApiAggregator.Infrastructure.Http;

/// <summary>Waits for the whole answer of a source, not only for its headers.</summary>
/// <remarks>This way the measured time, the timeouts and the retry cover the body too.</remarks>
internal sealed class BufferingHandler : DelegatingHandler
{
    /// <inheritdoc/>
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);

        try
        {
            await response.Content.LoadIntoBufferAsync(cancellationToken);

            return response;
        }
        catch
        {
            response.Dispose();

            throw;
        }
    }
}
