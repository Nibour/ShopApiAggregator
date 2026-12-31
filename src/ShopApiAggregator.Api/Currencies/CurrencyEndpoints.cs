using Microsoft.AspNetCore.Http.HttpResults;
using ShopApiAggregator.Api.Currencies.Dto;
using ShopApiAggregator.Application.Currencies;

namespace ShopApiAggregator.Api.Currencies;

internal static class CurrencyEndpoints
{
    public static void MapCurrencyEndpoints(this IEndpointRouteBuilder routes) =>
        routes.MapGroup("/currencies")
            .WithTags("Currencies")
            .MapGet(string.Empty, GetCurrenciesAsync)
            .WithName("GetCurrencies")
            .WithSummary("Lists the currencies prices can be compared in.")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static async Task<Results<Ok<CurrenciesResponse>, ProblemHttpResult>> GetCurrenciesAsync(
        CurrencyCatalog catalog, CancellationToken cancellationToken)
    {
        var currencies = await catalog.GetAsync(cancellationToken);

        if (currencies is null)
        {
            return TypedResults.Problem(
                "The list of currencies is unavailable right now. Please try again in a few minutes.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        return TypedResults.Ok(new CurrenciesResponse(currencies.ToResponse()));
    }
}
