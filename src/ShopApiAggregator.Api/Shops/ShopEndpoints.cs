using Microsoft.AspNetCore.Http.HttpResults;
using ShopApiAggregator.Application.Sources;

namespace ShopApiAggregator.Api.Shops;

/// <summary>The endpoint that lists the shops.</summary>
internal static class ShopEndpoints
{
    /// <summary>Maps the endpoint.</summary>
    /// <param name="routes">The routes to add it to.</param>
    public static void MapShopEndpoints(this IEndpointRouteBuilder routes) =>
        routes.MapGroup("/shops")
            .WithTags("Shops")
            .MapGet(string.Empty, GetShops)
            .WithName("GetShops")
            .WithSummary("Lists the shops that can be searched.");

    /// <summary>Lists the shops from the settings, without calling them.</summary>
    /// <param name="connectors">One connector for each shop.</param>
    /// <returns>The shops.</returns>
    private static Ok<ShopsResponse> GetShops(IEnumerable<IShopConnector> connectors) =>
        TypedResults.Ok(new ShopsResponse(connectors
            .Select(connector => new ShopResponse(connector.Shop.Name, connector.Shop.Website))
            .ToList()));
}
