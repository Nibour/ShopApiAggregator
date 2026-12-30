using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Domain.Tests.Statistics;

public class BucketLimitsTests
{
    [Test]
    [Arguments(0, PerformanceBucket.Fast)]
    [Arguments(99.9, PerformanceBucket.Fast)]
    [Arguments(100, PerformanceBucket.Average)]
    [Arguments(200, PerformanceBucket.Average)]
    [Arguments(200.1, PerformanceBucket.Slow)]
    public async Task Classify_BoundaryValue_ReturnsExpectedBucket(double milliseconds, PerformanceBucket expected)
    {
        var limits = new BucketLimits(FastBelowMs: 100, SlowAboveMs: 200);

        var bucket = limits.Classify(milliseconds);

        await Assert.That(bucket).IsEqualTo(expected);
    }
}
