namespace ShopApiAggregator.Domain.Statistics;

/// <summary>How quickly an external API answered.</summary>
public enum PerformanceBucket
{
    /// <summary>Faster than the average range.</summary>
    Fast,

    /// <summary>Within the average range.</summary>
    Average,

    /// <summary>Slower than the average range.</summary>
    Slow
}
