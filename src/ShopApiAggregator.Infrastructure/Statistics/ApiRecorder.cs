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
    private readonly Lock gate = new();

    /// <summary>All requests since startup.</summary>
    private readonly RunningAverage overall = new();

    /// <summary>All requests since startup, by bucket.</summary>
    private readonly SortedDictionary<PerformanceBucket, RunningAverage> buckets =
        new(Enum.GetValues<PerformanceBucket>().ToDictionary(bucket => bucket, _ => new RunningAverage()));

    /// <summary>The recent requests, oldest first.</summary>
    private readonly Queue<(long RecordedAt, TimeSpan Duration)> recentRequests = new();

    /// <summary>The average of the recent requests.</summary>
    private readonly RunningAverage recent = new();

    /// <summary>The number of failed requests since startup.</summary>
    private long failedRequests;

    /// <summary>Records one request.</summary>
    /// <param name="duration">How long the request took.</param>
    /// <param name="failed">Whether the request failed.</param>
    public void Record(TimeSpan duration, bool failed)
    {
        lock (gate)
        {
            overall.Add(duration);
            buckets[limits.Classify(duration.TotalMilliseconds)].Add(duration);
            failedRequests += failed ? 1 : 0;

            RemoveOld();
            recentRequests.Enqueue((time.GetTimestamp(), duration));
            recent.Add(duration);
        }
    }

    /// <summary>Reads the statistics since startup.</summary>
    /// <returns>The statistics.</returns>
    public ApiStatistics Read()
    {
        lock (gate)
        {
            var bucketStatistics = buckets
                .Select(bucket => new BucketStatistics(bucket.Key, bucket.Value.Requests, bucket.Value.Milliseconds))
                .ToList();

            return new ApiStatistics(name, overall.Requests, failedRequests, overall.Milliseconds, bucketStatistics);
        }
    }

    /// <summary>Reads the recent response times next to those since startup.</summary>
    /// <returns>The response times.</returns>
    public PerformanceWindow ReadWindow()
    {
        lock (gate)
        {
            RemoveOld();

            return new PerformanceWindow(overall.Milliseconds, recent.Milliseconds, recentRequests.Count);
        }
    }

    /// <summary>Removes the requests that are no longer recent.</summary>
    private void RemoveOld()
    {
        while (recentRequests.TryPeek(out var oldest) && time.GetElapsedTime(oldest.RecordedAt) > window)
        {
            recentRequests.Dequeue();
            recent.Remove(oldest.Duration);
        }
    }
}
