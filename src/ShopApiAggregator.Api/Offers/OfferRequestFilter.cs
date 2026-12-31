using ShopApiAggregator.Application.Currencies;
using ShopApiAggregator.Application.Sources;

namespace ShopApiAggregator.Api.Offers;

/// <summary>Rejects an offer search with wrong parameters before any shop is called.</summary>
/// <param name="shops">Contains the shops that can be chosen.</param>
/// <param name="currencies">The currencies that can be chosen.</param>
internal sealed class OfferRequestFilter(IShopRepository shops, CurrencyCatalog currencies) : IEndpointFilter
{
    /// <summary>The shortest text that can be searched for.</summary>
    private const int MinSearchLength = 2;

    /// <summary>The longest text that can be searched for.</summary>
    private const int MaxSearchLength = 100;

    /// <inheritdoc/>
    /// <remarks>The currency comes last, because checking it can take a request to an external API.</remarks>
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.Arguments.OfType<OfferRequest>().Single();
        var errors = new Dictionary<string, string[]>();

        CheckSearch(request, errors);
        await CheckShopAsync(request, errors, context.HttpContext.RequestAborted);
        CheckPrices(request, context.HttpContext.Request.Query, errors);
        CheckStock(request, context.HttpContext.Request.Query, errors);
        CheckEnum("sortBy", request.SortBy, context.HttpContext.Request.Query, errors);
        CheckEnum("sortOrder", request.SortOrder, context.HttpContext.Request.Query, errors);

        if (errors.Count == 0)
        {
            await CheckCurrencyAsync(request, errors, context.HttpContext.RequestAborted);
        }

        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        AcceptEmptyParameters(context.HttpContext.Response);

        return await next(context);
    }

    /// <summary>Lets the search continue although a price or the stock filter was sent empty.</summary>
    /// <param name="response">The response, which already has the status <c>400</c> in that case.</param>
    /// <remarks>
    /// ASP.NET Core can't read an empty number and would answer with an error, but still runs this filter first.
    /// Parameters that are really wrong were reported before this is called.
    /// </remarks>
    private static void AcceptEmptyParameters(HttpResponse response) => response.StatusCode = StatusCodes.Status200OK;

    /// <summary>Checks the length of the search text.</summary>
    /// <param name="request">The parameters.</param>
    /// <param name="errors">Collects the errors.</param>
    private static void CheckSearch(OfferRequest request, Dictionary<string, string[]> errors)
    {
        if (OfferRequest.Clean(request.Search) is not { Length: >= MinSearchLength and <= MaxSearchLength })
        {
            errors["search"] = [$"The search must have {MinSearchLength} to {MaxSearchLength} characters."];
        }
    }

    /// <summary>Checks the price range.</summary>
    /// <param name="request">The parameters.</param>
    /// <param name="query">The parameters as text.</param>
    /// <param name="errors">Collects the errors.</param>
    private static void CheckPrices(OfferRequest request, IQueryCollection query, Dictionary<string, string[]> errors)
    {
        CheckPrice("minPrice", request.MinPrice, query, errors);
        CheckPrice("maxPrice", request.MaxPrice, query, errors);

        if (errors.ContainsKey("minPrice") || errors.ContainsKey("maxPrice"))
        {
            return;
        }

        if (request.MinPrice > request.MaxPrice)
        {
            errors["minPrice"] = ["minPrice must not be above maxPrice."];
        }
    }

    /// <summary>Checks one end of the price range.</summary>
    /// <param name="name">The name of the parameter.</param>
    /// <param name="price">The price, or <see langword="null"/> if it is missing or can't be read.</param>
    /// <param name="query">The parameters as text.</param>
    /// <param name="errors">Collects the errors.</param>
    private static void CheckPrice(
        string name, decimal? price, IQueryCollection query, Dictionary<string, string[]> errors)
    {
        if (IsUnreadable(name, price, query) || HasComma(name, query))
        {
            errors[name] = [$"{name} must be a number, such as 99.90."];
        }
        else if (price < 0)
        {
            errors[name] = [$"{name} must not be negative."];
        }
    }

    /// <summary>Checks the stock filter.</summary>
    /// <param name="request">The parameters.</param>
    /// <param name="query">The parameters as text.</param>
    /// <param name="errors">Collects the errors.</param>
    private static void CheckStock(OfferRequest request, IQueryCollection query, Dictionary<string, string[]> errors)
    {
        if (IsUnreadable("inStock", request.InStock, query))
        {
            errors["inStock"] = ["inStock must be true or false."];
        }
    }

    /// <summary>Checks a parameter that has a fixed set of values.</summary>
    /// <typeparam name="TEnum">The values it can have.</typeparam>
    /// <param name="name">The name of the parameter.</param>
    /// <param name="value">The value, or <see langword="null"/> if it is missing or can't be read.</param>
    /// <param name="query">The parameters as text.</param>
    /// <param name="errors">Collects the errors.</param>
    private static void CheckEnum<TEnum>(
        string name, TEnum? value, IQueryCollection query, Dictionary<string, string[]> errors)
        where TEnum : struct, Enum
    {
        if (IsUnreadable(name, value, query))
        {
            errors[name] = [DescribeChoices(name, Enum.GetNames<TEnum>())];
        }
    }

    /// <summary>Describes which values a parameter can have.</summary>
    /// <param name="name">The name of the parameter.</param>
    /// <param name="choices">The values.</param>
    /// <returns>The error message.</returns>
    private static string DescribeChoices(string name, IEnumerable<string> choices) =>
        $"{name} must be one of: {string.Join(", ", choices)}.";

    /// <summary>Checks whether a parameter was sent but isn't of the right type.</summary>
    /// <typeparam name="T">The type of the parameter.</typeparam>
    /// <param name="name">The name of the parameter.</param>
    /// <param name="value">The value, or <see langword="null"/> if it is missing or can't be read.</param>
    /// <param name="query">The parameters as text.</param>
    /// <returns><see langword="true"/> if the parameter can't be read.</returns>
    /// <remarks>ASP.NET Core only reports that something is wrong, not which parameter.</remarks>
    private static bool IsUnreadable<T>(string name, T? value, IQueryCollection query)
        where T : struct => value is null && !string.IsNullOrWhiteSpace(query[name]);

    /// <summary>Checks whether a number was written with a comma.</summary>
    /// <param name="name">The name of the parameter.</param>
    /// <param name="query">The parameters as text.</param>
    /// <returns><see langword="true"/> if there is a comma.</returns>
    /// <remarks>ASP.NET Core ignores commas, so <c>1,5</c> would silently become 15.</remarks>
    private static bool HasComma(string name, IQueryCollection query) => query[name].ToString().Contains(',');

    /// <summary>Checks the shop.</summary>
    /// <param name="request">The parameters.</param>
    /// <param name="errors">Collects the errors.</param>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <returns>A task that ends with the check.</returns>
    /// <remarks>The shops come from the settings, so they can't be an enum.</remarks>
    private async Task CheckShopAsync(
        OfferRequest request, Dictionary<string, string[]> errors, CancellationToken cancellationToken)
    {
        var names = (await shops.GetAllAsync(cancellationToken)).Select(shop => shop.Name).ToList();

        if (OfferRequest.Clean(request.Shop) is { } shop && !names.Contains(shop, StringComparer.OrdinalIgnoreCase))
        {
            errors["shop"] = [DescribeChoices("shop", names)];
        }
    }

    /// <summary>Checks the currency.</summary>
    /// <param name="request">The parameters.</param>
    /// <param name="errors">Collects the errors.</param>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <returns>A task that ends with the check.</returns>
    private async Task CheckCurrencyAsync(
        OfferRequest request, Dictionary<string, string[]> errors, CancellationToken cancellationToken)
    {
        if (!await currencies.IsAcceptedAsync(request.CurrencyCode, cancellationToken))
        {
            errors["currency"] = ["The currency is unknown. See /api/v1/currencies for the codes."];
        }
    }
}
