using ShopApiAggregator.Application.Settings;

namespace ShopApiAggregator.Application.Sources;

/// <summary>How long data from the external APIs may be reused.</summary>
public sealed record CacheLifetimes
{
    /// <summary>The section these settings are read from.</summary>
    public const string SectionName = "Cache";

    /// <summary>Gets the lifetime of a shop's offers.</summary>
    [Positive]
    public TimeSpan ShopResults { get; init; } = TimeSpan.FromMinutes(10);

    /// <summary>Gets the lifetime of the exchange rates.</summary>
    [Positive]
    public TimeSpan ExchangeRates { get; init; } = TimeSpan.FromHours(6);

    /// <summary>Gets the lifetime of the list of currencies.</summary>
    [Positive]
    public TimeSpan Currencies { get; init; } = TimeSpan.FromHours(6);
}
