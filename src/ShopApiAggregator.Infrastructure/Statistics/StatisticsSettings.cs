using ShopApiAggregator.Application.Settings;

namespace ShopApiAggregator.Infrastructure.Statistics;

/// <summary>The response times that separate fast, average and slow requests in the statistics.</summary>
public sealed record StatisticsSettings
{
    /// <summary>The section these settings are read from.</summary>
    public const string SectionName = "Statistics";

    /// <summary>Gets the number of milliseconds below which a request is fast.</summary>
    [Positive]
    public double FastBelowMs { get; init; } = 100;

    /// <summary>Gets the number of milliseconds above which a request is slow.</summary>
    public double SlowAboveMs { get; init; } = 200;
}
