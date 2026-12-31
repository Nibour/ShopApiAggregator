using ShopApiAggregator.Domain.Currencies;

namespace ShopApiAggregator.Domain.Offers;

/// <summary>What a user searches for, and how the offers are filtered and sorted.</summary>
/// <param name="Search">The text to search for.</param>
/// <param name="Shop">The only shop to search, or <see langword="null"/> for all shops.</param>
/// <param name="Category">Text to find in the category, ignoring spaces around it, or <see langword="null"/>.</param>
/// <param name="Currency">The code of the currency to compare prices in.</param>
/// <param name="MinPrice">The lowest price in that currency, or <see langword="null"/> for no limit.</param>
/// <param name="MaxPrice">The highest price in that currency, or <see langword="null"/> for no limit.</param>
/// <param name="InStock">Whether offers must be in stock or out of stock, or <see langword="null"/> for both.</param>
/// <param name="SortBy">What to sort by.</param>
/// <param name="Descending">Whether to reverse the order. It has no effect on relevance.</param>
public sealed record OfferQuery(
    string Search,
    string? Shop,
    string? Category,
    string Currency,
    decimal? MinPrice,
    decimal? MaxPrice,
    bool? InStock,
    OfferSort SortBy,
    bool Descending)
{
    /// <summary>Gets the upper-case code of the currency to compare prices in.</summary>
    public string Currency { get; } = Currency.ToUpperInvariant();

    /// <summary>Combines the offers of the shops into one list, then converts, filters and sorts them.</summary>
    /// <param name="offersByShop">Each shop's offers, in the shop's own order.</param>
    /// <param name="rates">The exchange rates.</param>
    /// <returns>The matching offers with their prices in the chosen currency.</returns>
    /// <remarks>
    /// Shops put their best match first but give no score, so relevance is every shop's first offer, then every shop's
    /// second, and so on. Offers with the same price or name stay in that order.
    /// An offer without a converted price can't be compared: it never passes a price filter, and comes last when sorted
    /// by price, in either direction.
    /// </remarks>
    public IReadOnlyList<PricedOffer> Apply(IEnumerable<IReadOnlyList<Offer>> offersByShop, ExchangeRates rates)
    {
        var offers = offersByShop
            .SelectMany(shopOffers => shopOffers.Index())
            .OrderBy(position => position.Index)
            .Select(position => position.Item)
            .Where(offer => Category is null
                || offer.Category.Contains(Category.Trim(), StringComparison.OrdinalIgnoreCase))
            .Where(offer => InStock is null || offer.InStock == InStock)
            .Select(offer => new PricedOffer(offer, rates.Convert(offer.Price, offer.Currency, Currency), Currency))
            .Where(offer => MinPrice is null || offer.ConvertedPrice >= MinPrice)
            .Where(offer => MaxPrice is null || offer.ConvertedPrice <= MaxPrice);

        var sorted = (SortBy, Descending) switch
        {
            (OfferSort.Price, false) => offers.OrderBy(offer => offer.ConvertedPrice ?? decimal.MaxValue),
            (OfferSort.Price, true) => offers.OrderByDescending(offer => offer.ConvertedPrice),
            (OfferSort.Name, false) => offers.OrderBy(offer => offer.Offer.Name, StringComparer.OrdinalIgnoreCase),
            (OfferSort.Name, true) =>
                offers.OrderByDescending(offer => offer.Offer.Name, StringComparer.OrdinalIgnoreCase),
            _ => offers
        };

        return sorted.ToList();
    }
}
