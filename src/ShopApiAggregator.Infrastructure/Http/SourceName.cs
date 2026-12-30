namespace ShopApiAggregator.Infrastructure.Http;

/// <summary>The name of a source that has an HTTP client.</summary>
/// <param name="Value">The name.</param>
/// <remarks>Registered with each client, so that the statistics know every source without a second list.</remarks>
internal sealed record SourceName(string Value);
