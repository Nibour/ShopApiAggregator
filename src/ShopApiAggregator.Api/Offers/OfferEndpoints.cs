using Microsoft.AspNetCore.Http.HttpResults;
using ShopApiAggregator.Application.Offers;

namespace ShopApiAggregator.Api.Offers;

/// <summary>The endpoint that searches for offers.</summary>
internal static class OfferEndpoints
{
    /// <summary>Maps the endpoint.</summary>
    /// <param name="routes">The routes to add it to.</param>
    public static void MapOfferEndpoints(this IEndpointRouteBuilder routes) =>
        routes.MapGroup("/offers")
            .WithTags("Offers")
            .MapGet(string.Empty, SearchOffersAsync)
            .AddEndpointFilter<OfferRequestFilter>()
            .WithName("SearchOffers")
            .WithSummary("Searches all shops and returns their offers in one list.")
            .WithDescription("A shop that is unavailable adds no offers, so an empty list can also mean that no shop answered.")
            .ProducesValidationProblem();

    /// <summary>Searches for offers.</summary>
    /// <param name="request">The parameters, already checked by <see cref="OfferRequestFilter"/>.</param>
    /// <param name="search">Searches the shops.</param>
    /// <param name="cancellationToken">Cancelled when the user leaves.</param>
    /// <returns>The offers.</returns>
    private static async Task<Ok<OffersResponse>> SearchOffersAsync(
        [AsParameters] OfferRequest request, OfferSearch search, CancellationToken cancellationToken)
    {
        var offers = await search.SearchAsync(request.ToQuery(), cancellationToken);

        return TypedResults.Ok(new OffersResponse(offers.Select(OfferResponse.From).ToList()));
    }
}
