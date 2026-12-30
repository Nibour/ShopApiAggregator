using ShopApiAggregator.Domain.Offers;

namespace ShopApiAggregator.Api.Offers;

/// <summary>An offer in the answer.</summary>
/// <param name="Shop">The name of the shop.</param>
/// <param name="Name">The name of the product.</param>
/// <param name="Category">The shop's own category, which can be empty.</param>
/// <param name="Price">The price the shop asks.</param>
/// <param name="Currency">The currency of that price.</param>
/// <param name="ConvertedPrice">The price in the chosen currency, or <see langword="null"/> without an exchange rate.</param>
/// <param name="ConvertedCurrency">The chosen currency.</param>
/// <param name="InStock">Whether the product is in stock.</param>
/// <param name="Url">The link to the product.</param>
public sealed record OfferResponse(
    string Shop,
    string Name,
    string Category,
    decimal Price,
    string Currency,
    decimal? ConvertedPrice,
    string ConvertedCurrency,
    bool InStock,
    Uri Url)
{
    /// <summary>Creates the answer for an offer.</summary>
    /// <param name="priced">The offer.</param>
    /// <returns>The answer.</returns>
    internal static OfferResponse From(PricedOffer priced) => new(
        priced.Offer.Shop,
        priced.Offer.Name,
        priced.Offer.Category,
        priced.Offer.Price,
        priced.Offer.Currency,
        priced.ConvertedPrice,
        priced.ConvertedCurrency,
        priced.Offer.InStock,
        priced.Offer.Url);
}
