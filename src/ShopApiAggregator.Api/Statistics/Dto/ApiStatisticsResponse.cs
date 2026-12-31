namespace ShopApiAggregator.Api.Statistics.Dto;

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
    IReadOnlyList<BucketResponse> Buckets);
