using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Application.Statistics;

/// <summary>Remembers how the external APIs performed.</summary>
public interface IStatisticsStore
{
    /// <summary>Records one request.</summary>
    /// <param name="api">The name of the external API.</param>
    /// <param name="duration">How long the request took.</param>
    /// <param name="failed">Whether the request failed.</param>
    void Record(string api, TimeSpan duration, bool failed);

    /// <summary>Reads the statistics since startup.</summary>
    /// <returns>The statistics of every external API, including those without requests.</returns>
    IReadOnlyList<ApiStatistics> Read();

    /// <summary>Reads an external API's recent response times next to those since startup.</summary>
    /// <param name="api">The name of the external API.</param>
    /// <returns>The response times.</returns>
    PerformanceWindow ReadWindow(string api);
}
