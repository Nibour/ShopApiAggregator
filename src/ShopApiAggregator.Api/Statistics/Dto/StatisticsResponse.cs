namespace ShopApiAggregator.Api.Statistics.Dto;

/// <summary>The requests sent to the external APIs since startup.</summary>
/// <param name="Apis">The external APIs, including those without requests.</param>
public sealed record StatisticsResponse(IReadOnlyList<ApiStatisticsResponse> Apis);
