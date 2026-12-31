using System.Collections.Immutable;

namespace ShopApiAggregator.Domain.Statistics;

/// <summary>The requests sent to one external API since startup.</summary>
/// <param name="Name">The name of the external API.</param>
/// <remarks>
/// An instance never changes, so a store can save it and replace it as a whole. Only recent requests are kept one by
/// one, so the memory used doesn't keep growing.
/// </remarks>
public sealed record ApiStatistics(string Name)
{
    /// <summary>Gets the requests, grouped by how quickly the API answered. Every bucket is listed.</summary>
    public IReadOnlyList<BucketStatistics> Buckets { get; init; } =
        [.. Enum.GetValues<PerformanceBucket>().Select(bucket => new BucketStatistics(bucket))];

    /// <summary>Gets the number of requests that failed.</summary>
    public long FailedRequests { get; init; }

    /// <summary>Gets the recent requests, oldest first.</summary>
    public ImmutableQueue<ApiRequest> RecentRequests { get; init; } = [];

    /// <summary>Gets the number of requests, including failed ones.</summary>
    public long TotalRequests => Buckets.Sum(bucket => bucket.Requests);

    /// <summary>Gets the average response time in milliseconds, or <see langword="null"/> without requests.</summary>
    public double? AverageResponseTimeMs =>
        TotalRequests == 0 ? null : Buckets.Sum(bucket => bucket.TotalDuration.TotalMilliseconds) / TotalRequests;

    /// <summary>Adds a request.</summary>
    /// <param name="request">The request.</param>
    /// <param name="limits">Sorts the request into a bucket.</param>
    /// <param name="window">How long a request counts as recent. Older ones stay in the totals only.</param>
    /// <returns>The statistics with the request.</returns>
    public ApiStatistics Add(ApiRequest request, BucketLimits limits, TimeSpan window)
    {
        var bucket = limits.Classify(request.Duration.TotalMilliseconds);
        var recent = RecentRequests.Enqueue(request);

        while (recent.Peek().EndedAt < request.EndedAt - window)
        {
            recent = recent.Dequeue();
        }

        return this with
        {
            Buckets = [.. Buckets.Select(current => current.Bucket != bucket ? current : current with
            {
                Requests = current.Requests + 1,
                TotalDuration = current.TotalDuration + request.Duration
            })],
            FailedRequests = request.Failed ? FailedRequests + 1 : FailedRequests,
            RecentRequests = recent
        };
    }

    /// <summary>Gets the recent response times next to those since startup.</summary>
    /// <param name="since">Requests that ended before this moment are not recent.</param>
    /// <returns>The response times.</returns>
    public PerformanceWindow GetWindow(DateTimeOffset since)
    {
        var recent = RecentRequests.Where(request => request.EndedAt >= since).ToList();

        return new PerformanceWindow(
            AverageResponseTimeMs,
            recent.Count == 0 ? null : recent.Average(request => request.Duration.TotalMilliseconds),
            recent.Count);
    }
}
