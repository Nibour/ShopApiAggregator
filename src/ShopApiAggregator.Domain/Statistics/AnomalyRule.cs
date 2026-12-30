namespace ShopApiAggregator.Domain.Statistics;

/// <summary>Decides whether an external API has become unusually slow.</summary>
/// <param name="PercentAbove">How far the recent average must exceed the average since startup, in percent.</param>
/// <param name="MinimumRequests">How many recent requests are needed to judge.</param>
/// <remarks>The minimum keeps a single slow request from counting as a trend.</remarks>
public sealed record AnomalyRule(double PercentAbove, int MinimumRequests)
{
    /// <summary>Checks an external API's response times.</summary>
    /// <param name="window">The response times to check.</param>
    /// <returns><see langword="true"/> if the API is unusually slow.</returns>
    public bool IsAnomaly(PerformanceWindow window) =>
        window.RecentRequests >= MinimumRequests
        && window.RecentAverageMs > window.OverallAverageMs * (1 + (PercentAbove / 100));
}
