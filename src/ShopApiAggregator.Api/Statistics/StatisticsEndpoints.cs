using Microsoft.AspNetCore.Http.HttpResults;
using ShopApiAggregator.Api.Statistics.Dto;
using ShopApiAggregator.Application.Statistics;

namespace ShopApiAggregator.Api.Statistics;

/// <summary>The endpoint that reports how the external APIs perform.</summary>
internal static class StatisticsEndpoints
{
    /// <summary>Maps the endpoint.</summary>
    /// <param name="routes">The routes to add it to.</param>
    public static void MapStatisticsEndpoints(this IEndpointRouteBuilder routes) =>
        routes.MapGroup("/statistics")
            .WithTags("Statistics")
            .MapGet(string.Empty, GetStatisticsAsync)
            .WithName("GetStatistics")
            .WithSummary("Reports the requests sent to each external API since startup.")
            .WithDescription("Answers from the cache are not requests, so they don't count.");

    /// <summary>Reads the statistics.</summary>
    /// <param name="report">Reports the statistics.</param>
    /// <param name="cancellationToken">Cancelled when the user leaves.</param>
    /// <returns>The statistics.</returns>
    private static async Task<Ok<StatisticsResponse>> GetStatisticsAsync(
        StatisticsReport report, CancellationToken cancellationToken)
    {
        var statistics = await report.GetAsync(cancellationToken);

        return TypedResults.Ok(new StatisticsResponse(statistics.ToResponse()));
    }
}
