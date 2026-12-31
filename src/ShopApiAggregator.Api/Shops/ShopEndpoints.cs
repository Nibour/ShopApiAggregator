using Microsoft.AspNetCore.Http.HttpResults;
using ShopApiAggregator.Api.Shops.Dto;
using ShopApiAggregator.Application.Sources;

namespace ShopApiAggregator.Api.Shops;

internal static class ShopEndpoints
{
    public static void MapShopEndpoints(this IEndpointRouteBuilder routes) =>
        routes.MapGroup("/shops")
            .WithTags("Shops")
            .MapGet(string.Empty, GetShopsAsync)
            .WithName("GetShops")
            .WithSummary("Lists the shops that can be searched.");

    private static async Task<Ok<ShopsResponse>> GetShopsAsync(
        IShopRepository shops, CancellationToken cancellationToken) =>
        TypedResults.Ok(new ShopsResponse((await shops.GetAllAsync(cancellationToken)).ToResponse()));
}
