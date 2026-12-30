using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Api.Statistics;

/// <summary>The requests of one performance bucket in the answer.</summary>
/// <param name="Name">The bucket.</param>
/// <param name="Requests">The number of requests.</param>
/// <param name="AverageResponseTimeMs">Their average response time in milliseconds, or <see langword="null"/> without requests.</param>
public sealed record BucketResponse(PerformanceBucket Name, long Requests, double? AverageResponseTimeMs)
{
    /// <summary>Creates the answer for a bucket.</summary>
    /// <param name="bucket">The bucket.</param>
    /// <returns>The answer.</returns>
    internal static BucketResponse From(BucketStatistics bucket) => new(
        bucket.Bucket,
        bucket.Requests,
        ApiStatisticsResponse.Round(bucket.AverageResponseTimeMs));
}
