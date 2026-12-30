namespace ShopApiAggregator.Domain.Statistics;

/// <summary>The requests to one external API that fall into one bucket.</summary>
/// <param name="Bucket">The bucket.</param>
/// <param name="Requests">The number of requests in the bucket.</param>
/// <param name="AverageResponseTimeMs">Their average response time in milliseconds, or <see langword="null"/> without requests.</param>
public sealed record BucketStatistics(PerformanceBucket Bucket, long Requests, double? AverageResponseTimeMs);
