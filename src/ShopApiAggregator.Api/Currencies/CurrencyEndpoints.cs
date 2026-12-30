using Microsoft.AspNetCore.Http.HttpResults;
using ShopApiAggregator.Application.Currencies;

namespace ShopApiAggregator.Api.Currencies;

/// <summary>The endpoint that lists the currencies.</summary>
internal static class CurrencyEndpoints
{
    /// <summary>Maps the endpoint.</summary>
    /// <param name="routes">The routes to add it to.</param>
    public static void MapCurrencyEndpoints(this IEndpointRouteBuilder routes) =>
        routes.MapGroup("/currencies")
            .WithTags("Currencies")
            .MapGet(string.Empty, GetCurrenciesAsync)
            .WithName("GetCurrencies")
            .WithSummary("Lists the currencies prices can be compared in.")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    /// <summary>Lists the currencies.</summary>
    /// <param name="catalog">Knows the currencies.</param>
    /// <param name="cancellationToken">Cancelled when the user leaves.</param>
    /// <returns>The currencies, or <c>503</c> if the list is unavailable.</returns>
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

        return TypedResults.Ok(new CurrenciesResponse(currencies
            .Select(currency => new CurrencyResponse(currency.Code, currency.Name))
            .ToList()));
    }
}
