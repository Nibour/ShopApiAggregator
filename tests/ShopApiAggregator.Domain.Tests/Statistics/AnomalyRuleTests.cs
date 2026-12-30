using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Domain.Tests.Statistics;

public class AnomalyRuleTests
{
    private static readonly AnomalyRule Rule = new(PercentAbove: 50, MinimumRequests: 3);

    [Test]
    public async Task IsAnomaly_RecentAverageAboveLimit_ReturnsTrue()
    {
        var window = new PerformanceWindow(OverallAverageMs: 100, RecentAverageMs: 150.1, RecentRequests: 3);

        await Assert.That(Rule.IsAnomaly(window)).IsTrue();
    }

    [Test]
    [Arguments(150)]
    [Arguments(120)]
    [Arguments(80)]
    public async Task IsAnomaly_RecentAverageWithinLimit_ReturnsFalse(double recentAverageMs)
    {
        var window = new PerformanceWindow(OverallAverageMs: 100, recentAverageMs, RecentRequests: 3);

        await Assert.That(Rule.IsAnomaly(window)).IsFalse();
    }

    [Test]
    public async Task IsAnomaly_TooFewRecentRequests_ReturnsFalse()
    {
        var window = new PerformanceWindow(OverallAverageMs: 100, RecentAverageMs: 500, RecentRequests: 2);

        await Assert.That(Rule.IsAnomaly(window)).IsFalse();
    }

    [Test]
    public async Task IsAnomaly_NoRequests_ReturnsFalse()
    {
        var window = new PerformanceWindow(OverallAverageMs: null, RecentAverageMs: null, RecentRequests: 0);

        await Assert.That(Rule.IsAnomaly(window)).IsFalse();
    }
}
