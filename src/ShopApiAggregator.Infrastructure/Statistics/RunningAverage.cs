namespace ShopApiAggregator.Infrastructure.Statistics;

/// <summary>Averages response times without keeping each one.</summary>
internal sealed class RunningAverage
{
    /// <summary>All response times added together.</summary>
    private TimeSpan _total;

    /// <summary>Gets the number of requests.</summary>
    public long Requests { get; private set; }

    /// <summary>Gets the average in milliseconds, or <see langword="null"/> without requests.</summary>
    public double? Milliseconds => Requests == 0 ? null : _total.TotalMilliseconds / Requests;

    /// <summary>Adds a request.</summary>
    /// <param name="duration">How long it took.</param>
    public void Add(TimeSpan duration)
    {
        _total += duration;
        Requests++;
    }

    /// <summary>Takes out a request that was added before.</summary>
    /// <param name="duration">How long it took.</param>
    public void Remove(TimeSpan duration)
    {
        _total -= duration;
        Requests--;
    }
}
