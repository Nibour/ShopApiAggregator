using Microsoft.AspNetCore.Http.HttpResults;
using ShopApiAggregator.Api.Statistics.Dto;
using ShopApiAggregator.Application.Statistics;

namespace ShopApiAggregator.Api.Statistics;

internal static class StatisticsEndpoints
{
    public static void MapStatisticsEndpoints(this IEndpointRouteBuilder routes) =>
        routes.MapGroup("/statistics")
            .WithTags("Statistics")
            .MapGet(string.Empty, GetStatisticsAsync)
            .WithName("GetStatistics")
            .WithSummary("Reports the requests sent to each external API since startup.")
            .WithDescription("Answers from the cache are not requests, so they don't count.");

    private static async Task<Ok<StatisticsResponse>> GetStatisticsAsync(
        StatisticsReport report, CancellationToken cancellationToken)
    {
        var statistics = await report.GetAsync(cancellationToken);

        return TypedResults.Ok(new StatisticsResponse(statistics.ToResponse()));
    }
}
