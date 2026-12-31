using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Domain.Tests.Statistics;

public class ApiStatisticsTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);
    private static readonly BucketLimits Limits = new(FastBelowMs: 100, SlowAboveMs: 200);
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(5);

    [Test]
    public async Task Constructor_NoRequests_HasEmptyBucketsAndNoAverages()
    {
        var statistics = new ApiStatistics("Shop");

        await Assert.That(statistics.TotalRequests).IsEqualTo(0);
        await Assert.That(statistics.FailedRequests).IsEqualTo(0);
        await Assert.That(statistics.AverageResponseTimeMs).IsNull();
        await Assert.That(statistics.Buckets.SequenceEqual([
            new BucketStatistics(PerformanceBucket.Fast),
            new BucketStatistics(PerformanceBucket.Average),
            new BucketStatistics(PerformanceBucket.Slow)
        ])).IsTrue();
        await Assert.That(statistics.Buckets.All(bucket => bucket.AverageResponseTimeMs is null)).IsTrue();
        await Assert.That(statistics.GetWindow(Start)).IsEqualTo(new PerformanceWindow(null, null, 0));
    }

    [Test]
    public async Task Add_MixedDurations_FillsBucketsAndTotals()
    {
        var statistics = new ApiStatistics("Shop")
            .Add(CreateRequest(50), Limits, Window)
            .Add(CreateRequest(150), Limits, Window)
            .Add(CreateRequest(400, failed: true), Limits, Window);

        await Assert.That(statistics.TotalRequests).IsEqualTo(3);
        await Assert.That(statistics.FailedRequests).IsEqualTo(1);
        await Assert.That(statistics.AverageResponseTimeMs).IsEqualTo(200);
        await Assert.That(statistics.Buckets.SequenceEqual([
            new BucketStatistics(PerformanceBucket.Fast, 1, TimeSpan.FromMilliseconds(50)),
            new BucketStatistics(PerformanceBucket.Average, 1, TimeSpan.FromMilliseconds(150)),
            new BucketStatistics(PerformanceBucket.Slow, 1, TimeSpan.FromMilliseconds(400))
        ])).IsTrue();
    }

    [Test]
    public async Task Add_SameBucketTwice_AveragesTheBucket()
    {
        var statistics = new ApiStatistics("Shop")
            .Add(CreateRequest(300), Limits, Window)
            .Add(CreateRequest(500), Limits, Window);

        await Assert.That(statistics.Buckets[^1].Requests).IsEqualTo(2);
        await Assert.That(statistics.Buckets[^1].AverageResponseTimeMs).IsEqualTo(400);
    }

    [Test]
    public async Task Add_OldRequests_StayInTheTotalsOnly()
    {
        var statistics = new ApiStatistics("Shop")
            .Add(CreateRequest(100), Limits, Window)
            .Add(CreateRequest(300, minutesLater: 6), Limits, Window);

        await Assert.That(statistics.TotalRequests).IsEqualTo(2);
        await Assert.That(statistics.RecentRequests.Count()).IsEqualTo(1);
        await Assert.That(statistics.GetWindow(Start.AddMinutes(1))).IsEqualTo(new PerformanceWindow(200, 300, 1));
    }

    [Test]
    public async Task Add_RequestExactlyAsOldAsTheWindow_IsStillRecent()
    {
        var statistics = new ApiStatistics("Shop")
            .Add(CreateRequest(100), Limits, Window)
            .Add(CreateRequest(300, minutesLater: 5), Limits, Window);

        await Assert.That(statistics.GetWindow(Start)).IsEqualTo(new PerformanceWindow(200, 200, 2));
    }

    [Test]
    public async Task GetWindow_AllRequestsOld_HasNoRecentAverage()
    {
        var statistics = new ApiStatistics("Shop").Add(CreateRequest(100), Limits, Window);

        await Assert.That(statistics.GetWindow(Start.AddMinutes(1))).IsEqualTo(new PerformanceWindow(100, null, 0));
    }

    private static ApiRequest CreateRequest(int milliseconds, bool failed = false, int minutesLater = 0) =>
        new(Start.AddMinutes(minutesLater), TimeSpan.FromMilliseconds(milliseconds), failed);
}
