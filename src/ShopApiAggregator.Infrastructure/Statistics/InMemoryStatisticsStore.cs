using ShopApiAggregator.Application.Statistics;
using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Infrastructure.Statistics;

/// <summary>Keeps the statistics in memory until the application stops.</summary>
/// <param name="apis">The names of the external APIs.</param>
/// <param name="limits">Sorts the requests into buckets.</param>
/// <param name="window">How far back a request still counts as recent.</param>
/// <param name="time">The clock.</param>
internal sealed class InMemoryStatisticsStore(
    IEnumerable<string> apis, BucketLimits limits, TimeSpan window, TimeProvider time) : IStatisticsStore
{
    /// <summary>One recorder for each external API.</summary>
    private readonly OrderedDictionary<string, ApiRecorder> _recorders =
        new(apis.Select(api => KeyValuePair.Create(api, new ApiRecorder(api, limits, window, time))));

    /// <inheritdoc/>
    public void Record(string api, TimeSpan duration, bool failed) => _recorders[api].Record(duration, failed);

    /// <inheritdoc/>
    public IReadOnlyList<ApiStatistics> Read() => _recorders.Values.Select(recorder => recorder.Read()).ToList();

    /// <inheritdoc/>
    public PerformanceWindow ReadWindow(string api) => _recorders[api].ReadWindow();
}
