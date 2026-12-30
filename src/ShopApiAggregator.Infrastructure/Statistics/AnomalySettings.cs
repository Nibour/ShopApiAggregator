using ShopApiAggregator.Application.Settings;

namespace ShopApiAggregator.Infrastructure.Statistics;

/// <summary>When an external API counts as unusually slow.</summary>
public sealed record AnomalySettings
{
    /// <summary>The section these settings are read from.</summary>
    public const string SectionName = "Anomalies";

    /// <summary>Gets the time between two checks.</summary>
    [Positive]
    public TimeSpan Interval { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>Gets how far back a request still counts as recent.</summary>
    [Positive]
    public TimeSpan Window { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>Gets how far the recent average must exceed the average since startup, in percent.</summary>
    [Positive]
    public double PercentAbove { get; init; } = 50;

    /// <summary>Gets how many recent requests are needed to judge.</summary>
    [Positive]
    public int MinimumRequests { get; init; } = 3;
}
