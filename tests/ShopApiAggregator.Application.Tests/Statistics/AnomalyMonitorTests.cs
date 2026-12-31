using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using ShopApiAggregator.Application.Statistics;
using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Application.Tests.Statistics;

public class AnomalyMonitorTests
{
    /// <summary>A recent average in milliseconds, 75% above the average since startup, which is always 400.</summary>
    private const int Slow = 700;

    private const int Normal = 410;

    private readonly FakeTimeProvider clock = new();
    private readonly IStatisticsStore store = Substitute.For<IStatisticsStore>();
    private readonly FakeLogger<AnomalyMonitor> logger = new();

    [Test]
    public async Task CheckAsync_NothingUnusual_LogsNothing()
    {
        var monitor = CreateMonitor();

        await CheckWithAsync(monitor, Normal);
        await CheckWithAsync(monitor, first: null);

        await AssertLoggedAsync();
    }

    [Test]
    public async Task CheckAsync_AnomalyStarts_LogsWarningOnce()
    {
        var monitor = CreateMonitor();

        await CheckWithAsync(monitor, Slow);
        await CheckWithAsync(monitor, Slow);

        await AssertLoggedAsync(LogLevel.Warning);
        var message = logger.LatestRecord.Message;
        await Assert.That(message).Contains("First");
        await Assert.That(message).Contains("6 requests");
        await Assert.That(message).Contains("700 ms");
        await Assert.That(message).Contains("400 ms");
    }

    [Test]
    public async Task CheckAsync_AnomalyEnds_LogsInformationOnce()
    {
        var monitor = CreateMonitor();
        await CheckWithAsync(monitor, Slow);

        await CheckWithAsync(monitor, Normal);
        await CheckWithAsync(monitor, Normal);

        await AssertLoggedAsync(LogLevel.Warning, LogLevel.Information);
        await Assert.That(logger.LatestRecord.Message).Contains("First");
    }

    [Test]
    public async Task CheckAsync_AnomalyReturns_LogsWarningAgain()
    {
        var monitor = CreateMonitor();
        await CheckWithAsync(monitor, Slow);
        await CheckWithAsync(monitor, Normal);

        await CheckWithAsync(monitor, Slow);

        await AssertLoggedAsync(LogLevel.Warning, LogLevel.Information, LogLevel.Warning);
    }

    [Test]
    public async Task CheckAsync_TwoSources_AreTrackedSeparately()
    {
        var monitor = CreateMonitor();
        await CheckWithAsync(monitor, first: Slow, second: Normal);

        await CheckWithAsync(monitor, first: Slow, second: Slow);
        await CheckWithAsync(monitor, first: Normal, second: Slow);

        await AssertLoggedAsync(LogLevel.Warning, LogLevel.Warning, LogLevel.Information);
        var messages = logger.Collector.GetSnapshot().Select(log => log.Message).ToList();
        await Assert.That(messages[0]).Contains("First");
        await Assert.That(messages[1]).Contains("Second");
        await Assert.That(messages[2]).Contains("First");
    }

    [Test]
    public async Task CheckAsync_SlowRequestsOlderThanTheWindow_NoLongerCount()
    {
        var monitor = CreateMonitor(new AnomalySettings { Window = TimeSpan.FromMinutes(2) });
        await CheckWithAsync(monitor, Slow);

        clock.Advance(TimeSpan.FromMinutes(2));
        await monitor.CheckAsync(CancellationToken.None);
        await AssertLoggedAsync(LogLevel.Warning);

        clock.Advance(TimeSpan.FromSeconds(1));
        await monitor.CheckAsync(CancellationToken.None);
        await AssertLoggedAsync(LogLevel.Warning, LogLevel.Information);
    }

    [Test]
    [Arguments(75, 6, false)]
    [Arguments(74, 6, true)]
    [Arguments(74, 7, false)]
    public async Task CheckAsync_LimitsInSettings_AreUsed(double percentAbove, int minimumRequests, bool expectWarning)
    {
        var monitor = CreateMonitor(
            new AnomalySettings { PercentAbove = percentAbove, MinimumRequests = minimumRequests });

        await CheckWithAsync(monitor, Slow);

        await Assert.That(logger.Collector.Count).IsEqualTo(expectWarning ? 1 : 0);
    }

    private AnomalyMonitor CreateMonitor(AnomalySettings? settings = null) =>
        new(store, Options.Create(settings ?? new AnomalySettings()), clock, logger);

    /// <summary>Runs one check with these recent averages. The second source is normal unless given.</summary>
    private async Task CheckWithAsync(AnomalyMonitor monitor, int? first, int? second = Normal)
    {
        store.GetAllAsync(Arg.Any<CancellationToken>())
            .Returns([CreateStatistics("First", first), CreateStatistics("Second", second)]);

        await monitor.CheckAsync(CancellationToken.None);
    }

    /// <summary>Creates statistics with six recent requests that all took this long, or without any.</summary>
    private ApiStatistics CreateStatistics(string api, int? recentMs) => new(api)
    {
        Buckets = [new BucketStatistics(PerformanceBucket.Slow, 100, TimeSpan.FromMilliseconds(100 * 400))],
        RecentRequests = recentMs is { } milliseconds
            ? [.. Enumerable.Repeat(
                new ApiRequest(clock.GetUtcNow(), TimeSpan.FromMilliseconds(milliseconds), Failed: false), count: 6)]
            : []
    };

    private async Task AssertLoggedAsync(params LogLevel[] expected) =>
        await Assert.That(logger.Collector.GetSnapshot().Select(log => log.Level).SequenceEqual(expected)).IsTrue();
}
