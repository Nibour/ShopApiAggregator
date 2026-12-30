namespace ShopApiAggregator.Infrastructure.Http;

/// <summary>Reports that a request wasn't sent, because we already sent the source as many as we allow ourselves.</summary>
/// <param name="source">The name of the source.</param>
/// <remarks>This is not a failure of the source.</remarks>
public sealed class RequestLimitReachedException(string source)
    : Exception($"The request limit for {source} is reached.");
