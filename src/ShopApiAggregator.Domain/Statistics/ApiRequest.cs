namespace ShopApiAggregator.Domain.Statistics;

/// <summary>One request that was sent to an external API.</summary>
/// <param name="EndedAt">When the request ended.</param>
/// <param name="Duration">How long it took.</param>
/// <param name="Failed">Whether it failed.</param>
public sealed record ApiRequest(DateTimeOffset EndedAt, TimeSpan Duration, bool Failed);
