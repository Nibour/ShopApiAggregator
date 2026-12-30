using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using ShopApiAggregator.Application.Currencies;
using ShopApiAggregator.Application.Offers;

namespace ShopApiAggregator.Api.Offers;

/// <summary>The parameters of an offer search, as the user sent them.</summary>
/// <remarks>An empty parameter means the same as a missing one, because forms and API tools often send those.</remarks>
public sealed record OfferRequest
{
    /// <summary>What offers can be sorted by.</summary>
    internal static readonly IReadOnlyDictionary<string, OfferSort> SortFields =
        new Dictionary<string, OfferSort>(StringComparer.OrdinalIgnoreCase)
        {
            ["relevance"] = OfferSort.Relevance,
            ["price"] = OfferSort.Price,
            ["name"] = OfferSort.Name
        };

    /// <summary>The directions offers can be sorted in, and whether each is descending.</summary>
    internal static readonly IReadOnlyDictionary<string, bool> SortOrders =
        new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase) { ["asc"] = false, ["desc"] = true };

    /// <summary>Gets the text to search for.</summary>
    [FromQuery(Name = "search")]
    [Description("The text to search for, 2 to 100 characters. Required.")]
    public string? Search { get; init; }

    /// <summary>Gets the name of the only shop to search.</summary>
    [FromQuery(Name = "shop")]
    [Description("Search only this shop. See /api/v1/shops for the names.")]
    public string? Shop { get; init; }

    /// <summary>Gets the text the category must contain.</summary>
    [FromQuery(Name = "category")]
    [Description("Only offers whose category contains this text.")]
    public string? Category { get; init; }

    /// <summary>Gets the code of the currency to compare prices in.</summary>
    [FromQuery(Name = "currency")]
    [Description("The currency to compare prices in. See /api/v1/currencies for the codes. Default: EUR.")]
    public string? Currency { get; init; }

    /// <summary>Gets the lowest price.</summary>
    [FromQuery(Name = "minPrice")]
    [Description("The lowest price, in the chosen currency.")]
    public decimal? MinPrice { get; init; }

    /// <summary>Gets the highest price.</summary>
    [FromQuery(Name = "maxPrice")]
    [Description("The highest price, in the chosen currency.")]
    public decimal? MaxPrice { get; init; }

    /// <summary>Gets whether offers must be in stock or out of stock.</summary>
    [FromQuery(Name = "inStock")]
    [Description("true for offers in stock, false for those out of stock.")]
    public bool? InStock { get; init; }

    /// <summary>Gets what to sort by.</summary>
    [FromQuery(Name = "sortBy")]
    [Description("What to sort by: relevance (default), price or name.")]
    public string? SortBy { get; init; }

    /// <summary>Gets the direction to sort in.</summary>
    [FromQuery(Name = "sortOrder")]
    [Description("The direction to sort in: asc (default) or desc. It has no effect on relevance.")]
    public string? SortOrder { get; init; }

    /// <summary>Gets the code of the chosen currency, or of the default one, in upper case.</summary>
    internal string CurrencyCode => Clean(Currency)?.ToUpperInvariant() ?? CurrencyCatalog.DefaultCode;

    /// <summary>Removes surrounding spaces from a parameter.</summary>
    /// <param name="value">The parameter.</param>
    /// <returns>The text, or <see langword="null"/> if nothing is left.</returns>
    internal static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Turns the parameters into a query. They must be valid.</summary>
    /// <returns>The query.</returns>
    internal OfferQuery ToQuery() => new(
        Clean(Search) ?? string.Empty,
        Clean(Shop),
        Clean(Category),
        CurrencyCode,
        MinPrice,
        MaxPrice,
        InStock,
        Clean(SortBy) is { } field ? SortFields[field] : OfferSort.Relevance,
        Clean(SortOrder) is { } order && SortOrders[order]);
}
