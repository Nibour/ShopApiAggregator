using Microsoft.Extensions.Options;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Domain.Currencies;
using ShopApiAggregator.Domain.Offers;

namespace ShopApiAggregator.Application.Offers;

/// <summary>Searches the shops and combines their offers into one list.</summary>
/// <param name="shops">Contains the shops.</param>
/// <param name="connectors">One connector for each shop system.</param>
/// <param name="rateSource">Provides the exchange rates.</param>
/// <param name="gateway">Gets the data from the external APIs.</param>
/// <param name="lifetimes">How long the data may be reused.</param>
public sealed class OfferSearch(
    IShopRepository shops,
    IEnumerable<IShopConnector> connectors,
    IExchangeRateSource rateSource,
    ISourceGateway gateway,
    IOptions<CacheLifetimes> lifetimes)
{
    /// <summary>Searches the shops, then converts, filters and sorts their offers.</summary>
    /// <param name="query">What to search for, and how to filter and sort.</param>
    /// <param name="cancellationToken">Cancels the search.</param>
    /// <returns>The matching offers. A shop that is unavailable adds none.</returns>
    /// <remarks>
    /// All external APIs are asked at the same time, so a search takes as long as the slowest one.
    /// Filters are applied here rather than by the shops, so that one cached result serves every combination of them.
    /// </remarks>
    public async Task<IReadOnlyList<PricedOffer>> SearchAsync(OfferQuery query, CancellationToken cancellationToken)
    {
        var search = SearchText.Normalise(query.Search);
        var shopTasks = (await shops.GetAllAsync(cancellationToken))
            .Where(shop => IsSelected(shop, query.Shop))
            .Select(shop => SearchShopAsync(shop, search, cancellationToken))
            .ToList();
        var ratesTask = GetRatesAsync(cancellationToken);

        await Task.WhenAll([ratesTask, .. shopTasks]);

        var rates = await ratesTask;
        var offersByShop = await Task.WhenAll(shopTasks);
        var offers = Interleave(offersByShop)
            .Select(offer => Price(offer, rates, query.Currency))
            .Where(offer => Matches(offer, query));

        return Sort(offers, query).ToList();
    }

    /// <summary>Checks whether a shop takes part in the search.</summary>
    /// <param name="shop">The shop.</param>
    /// <param name="selected">The name of the only shop to search, or <see langword="null"/> for all shops.</param>
    /// <returns><see langword="true"/> if the shop takes part.</returns>
    private static bool IsSelected(Shop shop, string? selected) =>
        selected is null || shop.Name.Equals(selected, StringComparison.OrdinalIgnoreCase);

    /// <summary>Puts every shop's first offer first, then every shop's second, and so on.</summary>
    /// <param name="offersByShop">Each shop's offers, in the shop's own order.</param>
    /// <returns>All offers in one sequence.</returns>
    /// <remarks>Shops put their best match first but give no score, so their positions are all there is to compare.</remarks>
    private static IEnumerable<Offer> Interleave(IEnumerable<IReadOnlyList<Offer>> offersByShop) =>
        offersByShop
            .SelectMany(offers => offers.Index())
            .OrderBy(item => item.Index)
            .Select(item => item.Item);

    /// <summary>Adds the price in the chosen currency to an offer.</summary>
    /// <param name="offer">The offer.</param>
    /// <param name="rates">The exchange rates.</param>
    /// <param name="currency">The code of the chosen currency.</param>
    /// <returns>The offer with its converted price, if there is one.</returns>
    private static PricedOffer Price(Offer offer, ExchangeRates rates, string currency) =>
        new(offer, rates.Convert(offer.Price, offer.Currency, currency), currency);

    /// <summary>Checks an offer against the filters.</summary>
    /// <param name="offer">The offer.</param>
    /// <param name="query">The filters. Those that are <see langword="null"/> are not applied.</param>
    /// <returns><see langword="true"/> if the offer passes every filter.</returns>
    /// <remarks>An offer without a converted price never passes a price filter, because it can't be compared.</remarks>
    private static bool Matches(PricedOffer offer, OfferQuery query) =>
        (query.Category is null || offer.Offer.Category.Contains(query.Category, StringComparison.OrdinalIgnoreCase))
        && (query.MinPrice is null || offer.ConvertedPrice >= query.MinPrice)
        && (query.MaxPrice is null || offer.ConvertedPrice <= query.MaxPrice)
        && (query.InStock is null || offer.Offer.InStock == query.InStock);

    /// <summary>Sorts the offers.</summary>
    /// <param name="offers">The offers, in order of relevance.</param>
    /// <param name="query">What to sort by, and in which direction.</param>
    /// <returns>The sorted offers. Equal ones stay in order of relevance.</returns>
    private static IEnumerable<PricedOffer> Sort(IEnumerable<PricedOffer> offers, OfferQuery query) =>
        query.SortBy switch
        {
            OfferSort.Price => SortByPrice(offers, query.Descending),
            OfferSort.Name => SortByName(offers, query.Descending),
            _ => offers
        };

    /// <summary>Sorts the offers by converted price.</summary>
    /// <param name="offers">The offers.</param>
    /// <param name="descending">Whether the most expensive comes first.</param>
    /// <returns>The sorted offers. Those without a converted price come last in both directions.</returns>
    private static IEnumerable<PricedOffer> SortByPrice(IEnumerable<PricedOffer> offers, bool descending)
    {
        var pricedFirst = offers.OrderBy(offer => offer.ConvertedPrice is null);

        return descending
            ? pricedFirst.ThenByDescending(offer => offer.ConvertedPrice)
            : pricedFirst.ThenBy(offer => offer.ConvertedPrice);
    }

    /// <summary>Sorts the offers by product name, ignoring case.</summary>
    /// <param name="offers">The offers.</param>
    /// <param name="descending">Whether to sort from Z to A.</param>
    /// <returns>The sorted offers.</returns>
    private static IEnumerable<PricedOffer> SortByName(IEnumerable<PricedOffer> offers, bool descending) =>
        descending
            ? offers.OrderByDescending(offer => offer.Offer.Name, StringComparer.OrdinalIgnoreCase)
            : offers.OrderBy(offer => offer.Offer.Name, StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets one shop's offers.</summary>
    /// <param name="shop">The shop.</param>
    /// <param name="search">The normalised text to search for.</param>
    /// <param name="cancellationToken">Cancels the search.</param>
    /// <returns>The offers, or an empty list if the shop is unavailable.</returns>
    private async Task<IReadOnlyList<Offer>> SearchShopAsync(
        Shop shop, string search, CancellationToken cancellationToken) =>
        await gateway.GetAsync(
            shop.Name,
            $"offers:{search}",
            lifetimes.Value.ShopResults,
            token => connectors.Single(connector => connector.Kind == shop.Kind).SearchAsync(shop, search, token),
            cancellationToken)
        ?? [];

    /// <summary>Gets the exchange rates.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The rates, or <see cref="ExchangeRates.None"/> if they are unavailable.</returns>
    private async Task<ExchangeRates> GetRatesAsync(CancellationToken cancellationToken) =>
        await gateway.GetAsync(
            rateSource.Name,
            "rates",
            lifetimes.Value.ExchangeRates,
            rateSource.GetRatesAsync,
            cancellationToken)
        ?? ExchangeRates.None;
}
