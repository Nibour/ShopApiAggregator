namespace ShopApiAggregator.Domain.Statistics;

/// <summary>The requests to one external API that fall into one bucket.</summary>
/// <param name="Bucket">The bucket.</param>
/// <param name="Requests">The number of requests in the bucket.</param>
/// <param name="TotalDuration">Their response times added together.</param>
public sealed record BucketStatistics(PerformanceBucket Bucket, long Requests = 0, TimeSpan TotalDuration = default)
{
    /// <summary>Gets their average response time in milliseconds, or <see langword="null"/> without requests.</summary>
    public double? AverageResponseTimeMs => Requests == 0 ? null : TotalDuration.TotalMilliseconds / Requests;
}
