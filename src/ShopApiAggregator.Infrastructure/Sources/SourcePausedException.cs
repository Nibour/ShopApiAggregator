namespace ShopApiAggregator.Infrastructure.Sources;

/// <summary>Reports that a source wasn't called, because it failed a short while ago.</summary>
/// <param name="source">The name of the source.</param>
internal sealed class SourcePausedException(string source) : Exception($"{source} is paused.");
