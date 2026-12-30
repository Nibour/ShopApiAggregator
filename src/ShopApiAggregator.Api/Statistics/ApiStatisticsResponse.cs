using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Api.Statistics;

/// <summary>The requests to one external API in the answer.</summary>
/// <param name="Name">The name of the external API.</param>
/// <param name="TotalRequests">The number of requests since startup, including failed ones.</param>
/// <param name="FailedRequests">The number of requests that failed.</param>
/// <param name="AverageResponseTimeMs">The average response time in milliseconds, or <see langword="null"/> without requests.</param>
/// <param name="Buckets">The same requests, grouped by how quickly the API answered.</param>
public sealed record ApiStatisticsResponse(
    string Name,
    long TotalRequests,
    long FailedRequests,
    double? AverageResponseTimeMs,
    IReadOnlyList<BucketResponse> Buckets)
{
    /// <summary>Creates the answer for an external API.</summary>
    /// <param name="statistics">The statistics of the API.</param>
    /// <returns>The answer.</returns>
    internal static ApiStatisticsResponse From(ApiStatistics statistics) => new(
        statistics.Name,
        statistics.TotalRequests,
        statistics.FailedRequests,
        Round(statistics.AverageResponseTimeMs),
        statistics.Buckets.Select(BucketResponse.From).ToList());

    /// <summary>Rounds a response time to one decimal, which is precise enough to compare APIs.</summary>
    /// <param name="milliseconds">The response time.</param>
    /// <returns>The rounded response time.</returns>
    internal static double? Round(double? milliseconds) =>
        milliseconds is { } value ? Math.Round(value, 1) : null;
}
