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
            .MapGet(string.Empty, GetShopsAsync)
            .WithName("GetShops")
            .WithSummary("Lists the shops that can be searched.");

    /// <summary>Lists the shops from the settings, without calling them.</summary>
    /// <param name="shops">Contains the shops.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The shops.</returns>
    private static async Task<Ok<ShopsResponse>> GetShopsAsync(
        IShopRepository shops, CancellationToken cancellationToken) =>
        TypedResults.Ok(new ShopsResponse((await shops.GetAllAsync(cancellationToken))
            .Select(shop => new ShopResponse(shop.Name, shop.Website))
            .ToList()));
}
