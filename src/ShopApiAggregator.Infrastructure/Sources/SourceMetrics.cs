using System.Diagnostics.Metrics;

namespace ShopApiAggregator.Infrastructure.Sources;

/// <summary>Counts how the data of each source was obtained.</summary>
/// <param name="meterFactory">Creates the meter.</param>
public sealed class SourceMetrics(IMeterFactory meterFactory)
{
    /// <summary>The name of the meter, needed to export its metrics.</summary>
    public const string MeterName = "Nibour.ShopApiAggregator.Sources";

    /// <summary>The counter.</summary>
    private readonly Counter<long> results = meterFactory.Create(MeterName).CreateCounter<long>(
        "nibour.offers.source_results", "{result}", "How each source's data was obtained");

    /// <summary>Counts one result.</summary>
    /// <param name="source">The name of the source.</param>
    /// <param name="result">How the data was obtained: <c>fetched</c>, <c>cached</c> or <c>unavailable</c>.</param>
    internal void Count(string source, string result) =>
        results.Add(1, new("nibour.source.name", source), new("nibour.source.result", result));
}
