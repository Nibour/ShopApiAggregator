using Riok.Mapperly.Abstractions;
using ShopApiAggregator.Api.Statistics.Dto;
using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Api.Statistics;

/// <summary>Maps the statistics to the answer. Mapperly writes the code at build time.</summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class StatisticsMapper
{
    /// <summary>Turns the statistics into the answer.</summary>
    /// <param name="statistics">The statistics of each external API.</param>
    /// <returns>The external APIs in the answer.</returns>
    public static partial IReadOnlyList<ApiStatisticsResponse> ToResponse(this IReadOnlyList<ApiStatistics> statistics);

    /// <summary>Turns a bucket into its answer.</summary>
    /// <param name="bucket">The bucket.</param>
    /// <returns>The bucket in the answer.</returns>
    [MapProperty(nameof(BucketStatistics.Bucket), nameof(BucketResponse.Name))]
    private static partial BucketResponse ToResponse(BucketStatistics bucket);

    /// <summary>Rounds a response time to one decimal, which is precise enough to compare APIs.</summary>
    /// <param name="milliseconds">The response time.</param>
    /// <returns>The rounded response time.</returns>
    /// <remarks>Mapperly uses it for every <see cref="double"/>. All of them are response times.</remarks>
    private static double Round(double milliseconds) => Math.Round(milliseconds, 1);
}
