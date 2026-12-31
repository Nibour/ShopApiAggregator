using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using ShopApiAggregator.Application.Statistics;
using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Application.Tests.Statistics;

public class StatisticsRecorderTests
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero));

    [Test]
    public async Task RecordAsync_LimitsAndWindowInSettings_AreUsed()
    {
        var saved = new ApiStatistics("Shop");
        var store = Substitute.For<IStatisticsStore>();
        store.UpdateAsync(
                "Shop",
                Arg.Do<Func<ApiStatistics, ApiStatistics>>(change => saved = change(saved)),
                Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        var recorder = new StatisticsRecorder(
            store,
            Options.Create(new StatisticsSettings { FastBelowMs = 500, SlowAboveMs = 900 }),
            Options.Create(new AnomalySettings { Window = TimeSpan.FromMinutes(1) }),
            clock);

        await recorder.RecordAsync("Shop", TimeSpan.FromMilliseconds(400), failed: true, CancellationToken.None);
        clock.Advance(TimeSpan.FromMinutes(2));
        await recorder.RecordAsync("Shop", TimeSpan.FromMilliseconds(1_000), failed: false, CancellationToken.None);

        await Assert.That(saved.Buckets.Select(bucket => bucket.Requests).SequenceEqual([1L, 0L, 1L])).IsTrue();
        await Assert.That(saved.FailedRequests).IsEqualTo(1);
        await Assert.That(saved.RecentRequests.Single())
            .IsEqualTo(new ApiRequest(clock.GetUtcNow(), TimeSpan.FromMilliseconds(1_000), Failed: false));
    }
}
