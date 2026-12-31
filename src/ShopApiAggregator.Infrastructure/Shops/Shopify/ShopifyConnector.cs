using System.Globalization;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Domain.Offers;
using ShopApiAggregator.Infrastructure.Http;

namespace ShopApiAggregator.Infrastructure.Shops.Shopify;

/// <summary>Searches the shops that run on Shopify.</summary>
/// <param name="api">Sends the search to the shop.</param>
/// <param name="reader">Reads the products.</param>
internal sealed class ShopifyConnector(IShopifyApi api, ProductReader reader) : IShopConnector
{
    /// <inheritdoc/>
    public ShopKind Kind => ShopKind.Shopify;

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">The settings of the shop contain no currency.</exception>
    /// <remarks>
    /// The address of the shop may end with a slash or not. Shopify's answers don't contain the currency, so it comes
    /// from the settings. The query string of the links is removed, because Shopify only uses it to track which result
    /// was clicked.
    /// </remarks>
    public async Task<IReadOnlyList<Offer>> SearchAsync(
        Shop shop, string search, CancellationToken cancellationToken)
    {
        var currency = shop.Currency?.ToUpperInvariant()
            ?? throw new InvalidOperationException($"{shop.Name} needs a currency in the settings.");
        var response = await api.SearchProductsAsync(
            $"{shop.Website.AbsoluteUri.TrimEnd('/')}/search/suggest.json?resources[type]=product&resources[limit]=10",
            shop.Name,
            search,
            cancellationToken);

        return reader.ReadAll<ShopifyProduct>(
            shop.Name,
            response.Resources.Results.Products,
            SourceJson.CamelCase,
            product => new Offer(
                shop.Name,
                product.Title,
                product.Type,
                decimal.Parse(product.Price, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture),
                currency,
                product.Available,
                new Uri(shop.Website, product.Url.Split('?')[0])));
    }
}
