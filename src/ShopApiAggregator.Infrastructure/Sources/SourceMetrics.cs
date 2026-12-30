using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace ShopApiAggregator.Infrastructure.Sources;

/// <summary>Counts how the data of each source was obtained.</summary>
public sealed class SourceMetrics
{
    /// <summary>The name of the meter, needed to export its metrics.</summary>
    public const string MeterName = "Nibour.ShopApiAggregator.Sources";

    /// <summary>The counter.</summary>
    private readonly Counter<long> _results;

    /// <summary>Initializes a new instance of the <see cref="SourceMetrics"/> class.</summary>
    /// <param name="meterFactory">Creates the meter.</param>
    public SourceMetrics(IMeterFactory meterFactory) =>
        _results = meterFactory.Create(MeterName).CreateCounter<long>(
            "nibour.offers.source_results", "{result}", "How each source's data was obtained");

    /// <summary>Counts one result.</summary>
    /// <param name="source">The name of the source.</param>
    /// <param name="outcome">How the data was obtained.</param>
    internal void Count(string source, SourceOutcome outcome) =>
        _results.Add(1, new("nibour.source.name", source), new("nibour.source.result", NameOf(outcome)));

    /// <summary>Gets the name an outcome has in the metric.</summary>
    /// <param name="outcome">The outcome.</param>
    /// <returns>The name.</returns>
    private static string NameOf(SourceOutcome outcome) => outcome switch
    {
        SourceOutcome.Fetched => "fetched",
        SourceOutcome.Cached => "cached",
        SourceOutcome.Unavailable => "unavailable",
        _ => throw new UnreachableException()
    };
}
