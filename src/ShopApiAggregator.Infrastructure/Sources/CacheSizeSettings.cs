using ShopApiAggregator.Application.Settings;

namespace ShopApiAggregator.Infrastructure.Sources;

/// <summary>How much memory the cache may use.</summary>
/// <remarks>Without a limit, many different searches could use up the memory.</remarks>
public sealed record CacheSizeSettings
{
    /// <summary>The section these settings are read from.</summary>
    public const string SectionName = "Cache";

    /// <summary>Gets the approximate size of all cached data together, in bytes.</summary>
    [Positive]
    public long SizeLimitBytes { get; init; } = 50 * 1024 * 1024;
}
