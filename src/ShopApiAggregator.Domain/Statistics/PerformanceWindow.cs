namespace ShopApiAggregator.Domain.Statistics;

/// <summary>An external API's recent response times next to its response times since startup.</summary>
/// <param name="OverallAverageMs">The average since startup in milliseconds, or <see langword="null"/> without requests.</param>
/// <param name="RecentAverageMs">The recent average in milliseconds, or <see langword="null"/> without recent requests.</param>
/// <param name="RecentRequests">The number of recent requests.</param>
public sealed record PerformanceWindow(double? OverallAverageMs, double? RecentAverageMs, int RecentRequests);
