using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using NSubstitute;
using ShopApiAggregator.Application.Statistics;
using ShopApiAggregator.Domain.Statistics;
using ShopApiAggregator.Infrastructure.Statistics;

namespace ShopApiAggregator.Infrastructure.Tests.Statistics;

public class AnomalyMonitorTests
{
    private static readonly PerformanceWindow Slow = new(OverallAverageMs: 400, RecentAverageMs: 700, RecentRequests: 6);
    private static readonly PerformanceWindow Normal = new(OverallAverageMs: 400, RecentAverageMs: 410, RecentRequests: 6);

    private readonly IStatisticsStore store = Substitute.For<IStatisticsStore>();
    private readonly FakeLogger<AnomalyMonitor> logger = new();

    public AnomalyMonitorTests() => store.Read().Returns([CreateStatistics("First"), CreateStatistics("Second")]);

    [Test]
    public async Task Check_NothingUnusual_LogsNothing()
    {
        var monitor = CreateMonitor();

        CheckWith(monitor, Normal);
        CheckWith(monitor, new PerformanceWindow(null, null, 0));

        await AssertLoggedAsync();
    }

    [Test]
    public async Task Check_AnomalyStarts_LogsWarningOnce()
    {
        var monitor = CreateMonitor();

        CheckWith(monitor, Slow);
        CheckWith(monitor, Slow);

        await AssertLoggedAsync(LogLevel.Warning);
        var message = logger.LatestRecord.Message;
        await Assert.That(message).Contains("First");
        await Assert.That(message).Contains("6 requests");
        await Assert.That(message).Contains("700 ms");
        await Assert.That(message).Contains("400 ms");
    }

    [Test]
    public async Task Check_AnomalyEnds_LogsInformationOnce()
    {
        var monitor = CreateMonitor();
        CheckWith(monitor, Slow);

        CheckWith(monitor, Normal);
        CheckWith(monitor, Normal);

        await AssertLoggedAsync(LogLevel.Warning, LogLevel.Information);
        await Assert.That(logger.LatestRecord.Message).Contains("First");
    }

    [Test]
    public async Task Check_AnomalyReturns_LogsWarningAgain()
    {
        var monitor = CreateMonitor();
        CheckWith(monitor, Slow);
        CheckWith(monitor, Normal);

        CheckWith(monitor, Slow);

        await AssertLoggedAsync(LogLevel.Warning, LogLevel.Information, LogLevel.Warning);
    }

    [Test]
    public async Task Check_TwoSources_AreTrackedSeparately()
    {
        var monitor = CreateMonitor();
        CheckWith(monitor, first: Slow, second: Normal);

        CheckWith(monitor, first: Slow, second: Slow);
        CheckWith(monitor, first: Normal, second: Slow);

        await AssertLoggedAsync(LogLevel.Warning, LogLevel.Warning, LogLevel.Information);
        var messages = logger.Collector.GetSnapshot().Select(log => log.Message).ToList();
        await Assert.That(messages[0]).Contains("First");
        await Assert.That(messages[1]).Contains("Second");
        await Assert.That(messages[2]).Contains("First");
    }

    [Test]
    [Arguments(75, 6, false)]
    [Arguments(74, 6, true)]
    [Arguments(74, 7, false)]
    public async Task Check_LimitsInSettings_AreUsed(double percentAbove, int minimumRequests, bool expectWarning)
    {
        var monitor = CreateMonitor(
            new AnomalySettings { PercentAbove = percentAbove, MinimumRequests = minimumRequests });

        CheckWith(monitor, Slow);

        await Assert.That(logger.Collector.Count).IsEqualTo(expectWarning ? 1 : 0);
    }

    private static ApiStatistics CreateStatistics(string api) => new(api, 0, 0, null, []);

    private AnomalyMonitor CreateMonitor(AnomalySettings? settings = null) =>
        new(store, Options.Create(settings ?? new AnomalySettings()), logger);

    /// <summary>Runs one check with these response times. The second source is normal unless given.</summary>
    private void CheckWith(AnomalyMonitor monitor, PerformanceWindow first, PerformanceWindow? second = null)
    {
        store.ReadWindow("First").Returns(first);
        store.ReadWindow("Second").Returns(second ?? Normal);

        monitor.Check();
    }

    private async Task AssertLoggedAsync(params LogLevel[] expected) =>
        await Assert.That(logger.Collector.GetSnapshot().Select(log => log.Level).SequenceEqual(expected)).IsTrue();
}
