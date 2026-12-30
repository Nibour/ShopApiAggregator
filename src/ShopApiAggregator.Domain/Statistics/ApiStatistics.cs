namespace ShopApiAggregator.Domain.Statistics;

/// <summary>The requests sent to one external API since startup.</summary>
/// <param name="Name">The name of the external API.</param>
/// <param name="TotalRequests">The number of requests, including failed ones.</param>
/// <param name="FailedRequests">The number of requests that failed.</param>
/// <param name="AverageResponseTimeMs">The average response time in milliseconds, or <see langword="null"/> without requests.</param>
/// <param name="Buckets">The same requests, grouped by how quickly the API answered.</param>
public sealed record ApiStatistics(
    string Name,
    long TotalRequests,
    long FailedRequests,
    double? AverageResponseTimeMs,
    IReadOnlyList<BucketStatistics> Buckets);
