using Microsoft.AspNetCore.Http.HttpResults;
using ShopApiAggregator.Api.Offers.Dto;
using ShopApiAggregator.Application.Offers;

namespace ShopApiAggregator.Api.Offers;

internal static class OfferEndpoints
{
    public static void MapOfferEndpoints(this IEndpointRouteBuilder routes) =>
        routes.MapGroup("/offers")
            .WithTags("Offers")
            .MapGet(string.Empty, SearchOffersAsync)
            .AddEndpointFilter<OfferRequestFilter>()
            .WithName("SearchOffers")
            .WithSummary("Searches all shops and returns their offers in one list.")
            .WithDescription("A shop that is unavailable adds no offers, so an empty list can also mean that no shop answered.")
            .ProducesValidationProblem();

    private static async Task<Ok<OffersResponse>> SearchOffersAsync(
        [AsParameters] OfferRequest request, OfferSearch search, CancellationToken cancellationToken)
    {
        var offers = await search.SearchAsync(request.ToQuery(), cancellationToken);

        return TypedResults.Ok(new OffersResponse(offers.ToResponse()));
    }
}
