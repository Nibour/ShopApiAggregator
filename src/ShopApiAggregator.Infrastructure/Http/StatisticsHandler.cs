using ShopApiAggregator.Application.Statistics;

namespace ShopApiAggregator.Infrastructure.Http;

/// <summary>Records every request that is sent to a source.</summary>
/// <param name="recorder">Records the requests.</param>
/// <param name="time">The clock.</param>
internal sealed class StatisticsHandler(StatisticsRecorder recorder, TimeProvider time) : DelegatingHandler
{
    /// <summary>The option of a request that holds the name of its source.</summary>
    public const string Source = "Source";

    /// <inheritdoc/>
    /// <remarks>
    /// A request the caller cancelled is not recorded, because it says nothing about the source. Recording gets no
    /// token, because after a timeout the token of the request is already cancelled.
    /// </remarks>
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var started = time.GetTimestamp();
        var failed = true;

        try
        {
            var response = await base.SendAsync(request, cancellationToken);
            failed = !response.IsSuccessStatusCode;

            return response;
        }
        finally
        {
            if (request.Options.TryGetValue(new HttpRequestOptionsKey<string>(Source), out var source)
                && !CallerTokenHandler.HasCallerLeft(request))
            {
                await recorder.RecordAsync(source, time.GetElapsedTime(started), failed, CancellationToken.None);
            }
        }
    }
}
