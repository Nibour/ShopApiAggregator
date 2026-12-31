using ShopApiAggregator.Api.Offers.Dto;
using ShopApiAggregator.Application.Currencies;
using ShopApiAggregator.Application.Sources;

namespace ShopApiAggregator.Api.Offers;

/// <summary>Checks what annotations can't express, before any shop is called.</summary>
/// <param name="shops">Contains the shops that can be chosen.</param>
/// <param name="currencies">The currencies that can be chosen.</param>
internal sealed class OfferRequestFilter(IShopRepository shops, CurrencyCatalog currencies) : IEndpointFilter
{
    /// <inheritdoc/>
    /// <remarks>
    /// .NET takes a comma for a thousands separator, so <c>99,90</c> would silently become 9990. The two prices are
    /// only compared if neither has a comma, because they could be wrong otherwise.
    /// The currency comes last, because checking it can take a request to an external API.
    /// </remarks>
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.Arguments.OfType<OfferRequest>().Single();
        var query = context.HttpContext.Request.Query;
        var cancellationToken = context.HttpContext.RequestAborted;
        var errors = new Dictionary<string, string[]>();

        string[] prices = ["minPrice", "maxPrice"];
        foreach (var price in prices.Where(price => query[price].ToString().Contains(',')))
        {
            errors[price] = [$"{price} must be a number, such as 99.90."];
        }

        if (errors.Count == 0 && request.MinPrice > request.MaxPrice)
        {
            errors["minPrice"] = ["minPrice must not be above maxPrice."];
        }

        var shopNames = (await shops.GetAllAsync(cancellationToken)).Select(shop => shop.Name).ToList();
        if (request.Shop is not null && !shopNames.Contains(request.Shop, StringComparer.OrdinalIgnoreCase))
        {
            errors["shop"] = [$"shop must be one of: {string.Join(", ", shopNames)}."];
        }

        if (errors.Count == 0 && !await currencies.IsAcceptedAsync(request.Currency, cancellationToken))
        {
            errors["currency"] = ["The currency is unknown. See /api/v1/currencies for the codes."];
        }

        return errors.Count == 0 ? await next(context) : TypedResults.ValidationProblem(errors);
    }
}
