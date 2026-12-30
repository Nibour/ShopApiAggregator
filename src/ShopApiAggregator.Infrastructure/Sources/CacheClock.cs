using Microsoft.Extensions.Internal;

namespace ShopApiAggregator.Infrastructure.Sources;

/// <summary>Makes the cache use the same clock as everything else.</summary>
/// <param name="time">The clock.</param>
internal sealed class CacheClock(TimeProvider time) : ISystemClock
{
    /// <inheritdoc/>
    public DateTimeOffset UtcNow => time.GetUtcNow();
}
