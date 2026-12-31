using System.Globalization;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Domain.Offers;
using ShopApiAggregator.Infrastructure.Http;

namespace ShopApiAggregator.Infrastructure.Shops.Shopify;

/// <summary>Searches a Shopify shop.</summary>
/// <param name="shop">The shop.</param>
/// <param name="currency">The code of the currency of the shop's prices, which its answers don't contain.</param>
/// <param name="api">Sends the search to the shop.</param>
/// <param name="reader">Reads the products.</param>
internal sealed class ShopifyConnector(
    Shop shop, string currency, IShopifyApi api, ProductReader reader) : IShopConnector
{
    /// <inheritdoc/>
    public Shop Shop => shop;

    /// <inheritdoc/>
    /// <remarks>The address of the shop may end with a slash or not.</remarks>
    public async Task<IReadOnlyList<Offer>> SearchAsync(string search, CancellationToken cancellationToken)
    {
        var response = await api.SearchProductsAsync(
            $"{shop.Website.AbsoluteUri.TrimEnd('/')}/search/suggest.json?resources[type]=product&resources[limit]=10",
            shop.Name,
            search,
            cancellationToken);

        return reader.ReadAll<ShopifyProduct>(
            shop.Name, response.Resources.Results.Products, SourceJson.CamelCase, ToOffer);
    }

    /// <summary>Removes the query string from a link.</summary>
    /// <param name="url">The link.</param>
    /// <returns>The link without its query string.</returns>
    /// <remarks>Shopify uses it to track which search result was clicked.</remarks>
    private static string WithoutTracking(string url) => url.Split('?')[0];

    /// <summary>Turns a product into an offer.</summary>
    /// <param name="product">The product.</param>
    /// <returns>The offer.</returns>
    private Offer ToOffer(ShopifyProduct product) => new(
        shop.Name,
        product.Title,
        product.Type,
        decimal.Parse(product.Price, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture),
        currency.ToUpperInvariant(),
        product.Available,
        new Uri(shop.Website, WithoutTracking(product.Url)));
}
