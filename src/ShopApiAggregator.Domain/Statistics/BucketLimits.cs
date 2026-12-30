namespace ShopApiAggregator.Domain.Statistics;

/// <summary>The response times that separate fast, average and slow requests.</summary>
/// <param name="FastBelowMs">Requests that take less than this many milliseconds are fast.</param>
/// <param name="SlowAboveMs">Requests that take more than this many milliseconds are slow.</param>
/// <remarks>Both limits themselves belong to the average range.</remarks>
public sealed record BucketLimits(double FastBelowMs, double SlowAboveMs)
{
    /// <summary>Finds the bucket for a response time.</summary>
    /// <param name="milliseconds">The response time in milliseconds.</param>
    /// <returns>The bucket the response time belongs to.</returns>
    public PerformanceBucket Classify(double milliseconds)
    {
        if (milliseconds < FastBelowMs)
        {
            return PerformanceBucket.Fast;
        }

        return milliseconds > SlowAboveMs ? PerformanceBucket.Slow : PerformanceBucket.Average;
    }
}
