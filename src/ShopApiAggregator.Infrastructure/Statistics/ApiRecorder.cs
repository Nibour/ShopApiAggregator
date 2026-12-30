using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Infrastructure.Statistics;

/// <summary>Remembers the requests sent to one external API.</summary>
/// <param name="name">The name of the external API.</param>
/// <param name="limits">Sorts the requests into buckets.</param>
/// <param name="window">How far back a request still counts as recent.</param>
/// <param name="time">The clock.</param>
/// <remarks>
/// One lock protects everything, so that the numbers always fit together. Only recent requests are kept one by one,
/// so the memory used doesn't keep growing.
/// </remarks>
internal sealed class ApiRecorder(string name, BucketLimits limits, TimeSpan window, TimeProvider time)
{
    /// <summary>Protects all other fields.</summary>
    private readonly Lock _lock = new();

    /// <summary>All requests since startup.</summary>
    private readonly RunningAverage _overall = new();

    /// <summary>All requests since startup, by bucket.</summary>
    private readonly SortedDictionary<PerformanceBucket, RunningAverage> _buckets =
        new(Enum.GetValues<PerformanceBucket>().ToDictionary(bucket => bucket, _ => new RunningAverage()));

    /// <summary>The recent requests, oldest first.</summary>
    private readonly Queue<(long RecordedAt, TimeSpan Duration)> _recentRequests = new();

    /// <summary>The average of the recent requests.</summary>
    private readonly RunningAverage _recent = new();

    /// <summary>The number of failed requests since startup.</summary>
    private long _failed;

    /// <summary>Records one request.</summary>
    /// <param name="duration">How long the request took.</param>
    /// <param name="failed">Whether the request failed.</param>
    public void Record(TimeSpan duration, bool failed)
    {
        lock (_lock)
        {
            _overall.Add(duration);
            _buckets[limits.Classify(duration.TotalMilliseconds)].Add(duration);
            _failed += failed ? 1 : 0;

            RemoveOld();
            _recentRequests.Enqueue((time.GetTimestamp(), duration));
            _recent.Add(duration);
        }
    }

    /// <summary>Reads the statistics since startup.</summary>
    /// <returns>The statistics.</returns>
    public ApiStatistics Read()
    {
        lock (_lock)
        {
            var buckets = _buckets
                .Select(bucket => new BucketStatistics(bucket.Key, bucket.Value.Requests, bucket.Value.Milliseconds))
                .ToList();

            return new ApiStatistics(name, _overall.Requests, _failed, _overall.Milliseconds, buckets);
        }
    }

    /// <summary>Reads the recent response times next to those since startup.</summary>
    /// <returns>The response times.</returns>
    public PerformanceWindow ReadWindow()
    {
        lock (_lock)
        {
            RemoveOld();

            return new PerformanceWindow(_overall.Milliseconds, _recent.Milliseconds, _recentRequests.Count);
        }
    }

    /// <summary>Removes the requests that are no longer recent.</summary>
    private void RemoveOld()
    {
        while (_recentRequests.TryPeek(out var oldest) && time.GetElapsedTime(oldest.RecordedAt) > window)
        {
            _recentRequests.Dequeue();
            _recent.Remove(oldest.Duration);
        }
    }
}
