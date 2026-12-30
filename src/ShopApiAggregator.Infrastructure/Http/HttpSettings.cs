using ShopApiAggregator.Application.Settings;

namespace ShopApiAggregator.Infrastructure.Http;

/// <summary>How the external APIs are called.</summary>
public sealed record HttpSettings
{
    /// <summary>The section these settings are read from.</summary>
    public const string SectionName = "Http";

    /// <summary>Gets the longest time one attempt may take, including reading the answer.</summary>
    public TimeSpan AttemptTimeout { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>Gets the longest time a request may take, including its retry.</summary>
    public TimeSpan TotalTimeout { get; init; } = TimeSpan.FromSeconds(12);

    /// <summary>Gets the approximate time to wait before the retry.</summary>
    [Positive]
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromMilliseconds(500);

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
