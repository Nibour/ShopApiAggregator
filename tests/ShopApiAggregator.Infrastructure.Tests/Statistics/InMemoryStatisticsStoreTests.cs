using Microsoft.Extensions.Time.Testing;
using ShopApiAggregator.Domain.Statistics;
using ShopApiAggregator.Infrastructure.Statistics;

namespace ShopApiAggregator.Infrastructure.Tests.Statistics;

public class InMemoryStatisticsStoreTests
{
    private readonly FakeTimeProvider _clock = new();

    [Test]
    public async Task Read_NoRequests_ListsEveryApi()
    {
        var store = CreateStore("First", "Second");

        var statistics = store.Read();

        await Assert.That(statistics.Select(api => api.Name)).IsEquivalentTo(["First", "Second"]);

        foreach (var api in statistics)
        {
            await Assert.That(api.TotalRequests).IsEqualTo(0);
            await Assert.That(api.FailedRequests).IsEqualTo(0);
            await Assert.That(api.AverageResponseTimeMs).IsNull();
            await Assert.That(api.Buckets).IsEquivalentTo([
                new BucketStatistics(PerformanceBucket.Fast, 0, null),
                new BucketStatistics(PerformanceBucket.Average, 0, null),
                new BucketStatistics(PerformanceBucket.Slow, 0, null)
            ]);
        }
    }

    [Test]
    public async Task Record_MixedDurations_FillsBuckets()
    {
        var store = CreateStore("Shop", "Other");

        store.Record("Shop", TimeSpan.FromMilliseconds(50), failed: false);
        store.Record("Shop", TimeSpan.FromMilliseconds(150), failed: false);
        store.Record("Shop", TimeSpan.FromMilliseconds(400), failed: true);

        var shop = store.Read().Single(api => api.Name == "Shop");
        await Assert.That(shop.TotalRequests).IsEqualTo(3);
        await Assert.That(shop.FailedRequests).IsEqualTo(1);
        await Assert.That(shop.AverageResponseTimeMs).IsEqualTo(200);
        await Assert.That(shop.Buckets).IsEquivalentTo([
            new BucketStatistics(PerformanceBucket.Fast, 1, 50),
            new BucketStatistics(PerformanceBucket.Average, 1, 150),
            new BucketStatistics(PerformanceBucket.Slow, 1, 400)
        ]);
        await Assert.That(store.Read().Single(api => api.Name == "Other").TotalRequests).IsEqualTo(0);
    }

    [Test]
    public async Task Record_ManyThreads_LosesNothing()
    {
        const int Writers = 8;
        const int RequestsPerWriter = 10_000;
        var store = CreateStore("Shop");

        var writing = Task.WhenAll(Enumerable.Range(0, Writers).Select(writer => Task.Run(() =>
        {
            for (var request = 0; request < RequestsPerWriter; request++)
            {
                store.Record("Shop", TimeSpan.FromMilliseconds(request % 300), failed: request % 2 == 0);
            }
        })));
        var reading = Task.Run(() =>
        {
            var alwaysAddsUp = true;

            while (!writing.IsCompleted)
            {
                var shop = store.Read().Single();
                alwaysAddsUp &= shop.Buckets.Sum(bucket => bucket.Requests) == shop.TotalRequests;
            }

            return alwaysAddsUp;
        });
        await writing;

        await Assert.That(await reading).IsTrue();
        var result = store.Read().Single();
        await Assert.That(result.TotalRequests).IsEqualTo(Writers * RequestsPerWriter);
        await Assert.That(result.FailedRequests).IsEqualTo(Writers * RequestsPerWriter / 2);
    }

    [Test]
    public async Task ReadWindow_OldRequests_AreLeftOut()
    {
        var store = CreateStore("Shop");

        store.Record("Shop", TimeSpan.FromMilliseconds(100), failed: false);
        _clock.Advance(TimeSpan.FromMinutes(6));
        store.Record("Shop", TimeSpan.FromMilliseconds(300), failed: false);

        await Assert.That(store.ReadWindow("Shop")).IsEqualTo(new PerformanceWindow(200, 300, 1));
    }

    [Test]
    public async Task ReadWindow_AllRequestsOld_HasNoRecentAverage()
    {
        var store = CreateStore("Shop");

        store.Record("Shop", TimeSpan.FromMilliseconds(100), failed: false);
        _clock.Advance(TimeSpan.FromMinutes(6));

        await Assert.That(store.ReadWindow("Shop")).IsEqualTo(new PerformanceWindow(100, null, 0));
    }

    [Test]
    public async Task ReadWindow_NoRequests_HasNoAverages()
    {
        var store = CreateStore("Shop");

        await Assert.That(store.ReadWindow("Shop")).IsEqualTo(new PerformanceWindow(null, null, 0));
    }

    private InMemoryStatisticsStore CreateStore(params string[] apis) =>
        new(apis, new BucketLimits(100, 200), TimeSpan.FromMinutes(5), _clock);
}
