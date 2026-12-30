using System.Collections.Concurrent;
using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Infrastructure.Http;

namespace ShopApiAggregator.Infrastructure.Sources;

/// <summary>Remembers which sources should be left alone for a while.</summary>
/// <param name="settings">Contains the default and the longest pause.</param>
/// <param name="time">The clock.</param>
internal sealed class SourcePause(IOptions<HttpSettings> settings, TimeProvider time)
{
    /// <summary>When the last pause of each source ends.</summary>
    private readonly ConcurrentDictionary<string, DateTimeOffset> _endBySource = new();

    /// <summary>Checks whether a source is paused.</summary>
    /// <param name="source">The name of the source.</param>
    /// <returns><see langword="true"/> if the source must not be called now.</returns>
    public bool IsPaused(string source) =>
        _endBySource.TryGetValue(source, out var end) && time.GetUtcNow() < end;

    /// <summary>Pauses a source.</summary>
    /// <param name="source">The name of the source.</param>
    /// <param name="retryAfter">When the source asked us to come back, if it did.</param>
    /// <returns>The length of the pause.</returns>
    /// <remarks>A longer pause that is already running stays, because the source asked for it.</remarks>
    public TimeSpan Pause(string source, RetryConditionHeaderValue? retryAfter)
    {
        var now = time.GetUtcNow();
        var length = GetLength(retryAfter, now);
        var end = _endBySource.AddOrUpdate(
            source, now + length, (_, current) => current > now + length ? current : now + length);

        return end - now;
    }

    /// <summary>Works out how long to pause.</summary>
    /// <param name="retryAfter">When the source asked us to come back, if it did.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The length of the pause.</returns>
    /// <remarks>Zero and dates in the past are ignored, because they would mean calling a failing source at once.</remarks>
    private TimeSpan GetLength(RetryConditionHeaderValue? retryAfter, DateTimeOffset now)
    {
        var asked = retryAfter?.Delta ?? retryAfter?.Date - now;

        if (asked is not { } length || length <= TimeSpan.Zero)
        {
            return settings.Value.DefaultPause;
        }

        return length < settings.Value.MaxPause ? length : settings.Value.MaxPause;
    }
}
