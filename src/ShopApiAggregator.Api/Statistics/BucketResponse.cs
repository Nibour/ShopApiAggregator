using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Api.Statistics;

/// <summary>The requests of one performance bucket in the answer.</summary>
/// <param name="Name">The bucket: <c>fast</c>, <c>average</c> or <c>slow</c>.</param>
/// <param name="Requests">The number of requests.</param>
/// <param name="AverageResponseTimeMs">Their average response time in milliseconds, or <see langword="null"/> without requests.</param>
public sealed record BucketResponse(string Name, long Requests, double? AverageResponseTimeMs)
{
    /// <summary>Creates the answer for a bucket.</summary>
    /// <param name="bucket">The bucket.</param>
    /// <returns>The answer.</returns>
    internal static BucketResponse From(BucketStatistics bucket) => new(
        bucket.Bucket.ToString().ToLowerInvariant(),
        bucket.Requests,
        ApiStatisticsResponse.Round(bucket.AverageResponseTimeMs));
}
