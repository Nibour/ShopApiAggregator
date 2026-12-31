using Microsoft.Extensions.Options;
using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Application.Statistics;

/// <summary>Records the requests sent to the external APIs.</summary>
/// <param name="store">Saves the statistics.</param>
/// <param name="limits">Separate fast, average and slow requests.</param>
/// <param name="anomalies">Contain how long a request counts as recent.</param>
/// <param name="time">The clock.</param>
public sealed class StatisticsRecorder(
    IStatisticsStore store,
    IOptions<StatisticsSettings> limits,
    IOptions<AnomalySettings> anomalies,
    TimeProvider time)
{
    /// <summary>Records a request that has just ended.</summary>
    /// <param name="api">The name of the external API.</param>
    /// <param name="duration">How long the request took.</param>
    /// <param name="failed">Whether the request failed.</param>
    /// <param name="cancellationToken">Cancels recording.</param>
    /// <returns>A task that ends once the request is recorded.</returns>
    public Task RecordAsync(string api, TimeSpan duration, bool failed, CancellationToken cancellationToken)
    {
        var request = new ApiRequest(time.GetUtcNow(), duration, failed);
        var bucketLimits = new BucketLimits(limits.Value.FastBelowMs, limits.Value.SlowAboveMs);

        return store.UpdateAsync(
            api, statistics => statistics.Add(request, bucketLimits, anomalies.Value.Window), cancellationToken);
    }
}
