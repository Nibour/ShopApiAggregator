using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Api.Statistics.Dto;

/// <summary>The requests of one performance bucket in the answer.</summary>
/// <param name="Name">The bucket.</param>
/// <param name="Requests">The number of requests.</param>
/// <param name="AverageResponseTimeMs">Their average response time in milliseconds, or <see langword="null"/> without requests.</param>
public sealed record BucketResponse(PerformanceBucket Name, long Requests, double? AverageResponseTimeMs);
