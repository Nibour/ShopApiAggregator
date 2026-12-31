using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using ShopApiAggregator.Application.Currencies;
using ShopApiAggregator.Domain.Offers;

namespace ShopApiAggregator.Api.Offers;

/// <summary>The parameters of an offer search.</summary>
/// <param name="Search">The text to search for.</param>
/// <param name="Shop">The name of the only shop to search.</param>
/// <param name="Category">The text the category must contain.</param>
/// <param name="Currency">The code of the currency to compare prices in.</param>
/// <param name="MinPrice">The lowest price.</param>
/// <param name="MaxPrice">The highest price.</param>
/// <param name="InStock">Whether offers must be in stock or out of stock.</param>
/// <param name="SortBy">What to sort by.</param>
/// <param name="SortOrder">The direction to sort in.</param>
/// <remarks>.NET checks the annotations. <see cref="OfferRequestFilter"/> checks what they can't express.</remarks>
public sealed record OfferRequest(
    [property: FromQuery(Name = "search"), Required, StringLength(100, MinimumLength = 2)]
    [property: Description("The text to search for, 2 to 100 characters.")]
    string Search,
    [property: FromQuery(Name = "shop")]
    [property: Description("Search only this shop. See /api/v1/shops for the names.")]
    string? Shop = null,
    [property: FromQuery(Name = "category")]
    [property: Description("Only offers whose category contains this text.")]
    string? Category = null,
    [property: FromQuery(Name = "currency"), StringLength(3, MinimumLength = 3)]
    [property: Description("The currency to compare prices in. See /api/v1/currencies for the codes. Default: EUR.")]
    string Currency = CurrencyCatalog.DefaultCode,
    [property: FromQuery(Name = "minPrice"), Range(0, double.MaxValue, ErrorMessage = "minPrice must not be negative.")]
    [property: Description("The lowest price, in the chosen currency.")]
    decimal? MinPrice = null,
    [property: FromQuery(Name = "maxPrice"), Range(0, double.MaxValue, ErrorMessage = "maxPrice must not be negative.")]
    [property: Description("The highest price, in the chosen currency.")]
    decimal? MaxPrice = null,
    [property: FromQuery(Name = "inStock")]
    [property: Description("true for offers in stock, false for those out of stock.")]
    bool? InStock = null,
    [property: FromQuery(Name = "sortBy")]
    [property: Description("What to sort by: Relevance (default), Price or Name.")]
    OfferSort SortBy = OfferSort.Relevance,
    [property: FromQuery(Name = "sortOrder")]
    [property: Description("The direction to sort in: Ascending (default) or Descending. It has no effect on relevance.")]
    ListSortDirection SortOrder = ListSortDirection.Ascending) : IValidatableObject
{
    /// <inheritdoc/>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MinPrice > MaxPrice)
        {
            yield return new ValidationResult("minPrice must not be above maxPrice.", [nameof(MinPrice)]);
        }
    }

    /// <summary>Turns the parameters into a query.</summary>
    /// <returns>The query.</returns>
    internal OfferQuery ToQuery() => new(
        Search,
        Shop,
        Category,
        Currency,
        MinPrice,
        MaxPrice,
        InStock,
        SortBy,
        SortOrder == ListSortDirection.Descending);
}
