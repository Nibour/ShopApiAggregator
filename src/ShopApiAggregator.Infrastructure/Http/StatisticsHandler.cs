using ShopApiAggregator.Application.Statistics;

namespace ShopApiAggregator.Infrastructure.Http;

/// <summary>Records every request that is sent to a source.</summary>
/// <param name="source">The name of the source.</param>
/// <param name="recorder">Records the requests.</param>
/// <param name="time">The clock.</param>
internal sealed class StatisticsHandler(
    string source, StatisticsRecorder recorder, TimeProvider time) : DelegatingHandler
{
    /// <inheritdoc/>
    /// <remarks>
    /// A request the caller cancelled is not recorded, because it says nothing about the source. Recording gets no
    /// token, because after a timeout the token of the request is already cancelled.
    /// </remarks>
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var started = time.GetTimestamp();

        try
        {
            var response = await ReadWholeAnswerAsync(request, cancellationToken);
            await recorder.RecordAsync(
                source, time.GetElapsedTime(started), failed: !response.IsSuccessStatusCode, CancellationToken.None);

            return response;
        }
        catch (Exception) when (!CallerTokenHandler.HasCallerLeft(request))
        {
            await recorder.RecordAsync(source, time.GetElapsedTime(started), failed: true, CancellationToken.None);

            throw;
        }
    }

    /// <summary>Sends the request and waits for the complete answer.</summary>
    /// <param name="request">The request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The answer, with its body already in memory.</returns>
    /// <remarks>
    /// Normally only the headers have arrived at this point. Reading the body here makes the measured time, the
    /// timeouts and the retry cover it too.
    /// </remarks>
    private async Task<HttpResponseMessage> ReadWholeAnswerAsync(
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
