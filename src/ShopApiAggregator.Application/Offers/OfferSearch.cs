using Microsoft.Extensions.Options;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Domain.Currencies;
using ShopApiAggregator.Domain.Offers;

namespace ShopApiAggregator.Application.Offers;

/// <summary>Searches the shops for offers.</summary>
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
    /// <summary>Asks the shops and the exchange rates, and lets the query make one list of the answers.</summary>
    /// <param name="query">What to search for, and how to filter and sort.</param>
    /// <param name="cancellationToken">Cancels the search.</param>
    /// <returns>The matching offers. A shop that is unavailable adds none.</returns>
    /// <remarks>
    /// All external APIs are asked at the same time, so a search takes as long as the slowest one.
    /// Searches that differ only in letter case, spaces, filters or order share one cached result per shop.
    /// </remarks>
    public async Task<IReadOnlyList<PricedOffer>> SearchAsync(OfferQuery query, CancellationToken cancellationToken)
    {
        var words = query.Search.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var search = string.Join(' ', words).ToLowerInvariant();
        var selectedShops = (await shops.GetAllAsync(cancellationToken))
            .Where(shop => query.Shop is null || shop.Name.Equals(query.Shop, StringComparison.OrdinalIgnoreCase));

        var offersTask = Task.WhenAll(selectedShops.Select(shop => gateway.GetAsync(
            shop.Name,
            $"offers:{search}",
            lifetimes.Value.ShopResults,
            token => connectors.Single(connector => connector.Kind == shop.Kind).SearchAsync(shop, search, token),
            cancellationToken)));
        var ratesTask = gateway.GetAsync(
            rateSource.Name,
            "rates",
            lifetimes.Value.ExchangeRates,
            rateSource.GetRatesAsync,
            cancellationToken);

        var offersByShop = await offersTask;
        var rates = await ratesTask;

        return query.Apply(offersByShop.Select(offers => offers ?? []), rates ?? ExchangeRates.None);
    }
}
