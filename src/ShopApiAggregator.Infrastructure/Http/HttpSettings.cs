using ShopApiAggregator.Application.Settings;

namespace ShopApiAggregator.Infrastructure.Http;

/// <summary>How often the external APIs are called.</summary>
/// <remarks>
/// The timeouts and the retry are in the section <c>Http:Resilience</c>, which Microsoft's library reads.
/// </remarks>
public sealed record HttpSettings : ISettings
{
    /// <inheritdoc/>
    public static string SectionName => "Http";

    /// <summary>Gets the number of requests we allow ourselves to send to one source in a minute.</summary>
    [Positive]
    public int RequestsPerMinute { get; init; } = 30;

    /// <summary>Gets how long a failing source is paused when it doesn't say when to come back.</summary>
    [Positive]
    public TimeSpan DefaultPause { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>Gets the longest pause a source can ask for.</summary>
    [Positive]
    public TimeSpan MaxPause { get; init; } = TimeSpan.FromHours(1);
}
