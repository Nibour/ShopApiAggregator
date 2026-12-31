using ShopApiAggregator.Application.Settings;

namespace ShopApiAggregator.Application.Statistics;

/// <summary>The response times that separate fast, average and slow requests in the statistics.</summary>
public sealed record StatisticsSettings : ISettings
{
    /// <inheritdoc/>
    public static string SectionName => "Statistics";

    /// <summary>Gets the number of milliseconds below which a request is fast.</summary>
    [Positive]
    public double FastBelowMs { get; init; } = 100;

    /// <summary>Gets the number of milliseconds above which a request is slow.</summary>
    [Positive]
    public double SlowAboveMs { get; init; } = 200;
}
