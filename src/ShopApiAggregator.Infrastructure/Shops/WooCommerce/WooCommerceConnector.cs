using System.Globalization;
using System.Net;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Domain.Offers;
using ShopApiAggregator.Infrastructure.Http;

namespace ShopApiAggregator.Infrastructure.Shops.WooCommerce;

/// <summary>Searches a WooCommerce shop.</summary>
/// <param name="shop">The shop.</param>
/// <param name="api">Sends the search to the shop.</param>
/// <param name="reader">Reads the products.</param>
internal sealed class WooCommerceConnector(
    Shop shop, IWooCommerceApi api, ProductReader reader) : IShopConnector
{
    /// <inheritdoc/>
    public Shop Shop => shop;

    /// <inheritdoc/>
    /// <remarks>The address of the shop may end with a slash or not.</remarks>
    public async Task<IReadOnlyList<Offer>> SearchAsync(string search, CancellationToken cancellationToken)
    {
        var products = await api.SearchProductsAsync(
            $"{shop.Website.AbsoluteUri.TrimEnd('/')}/wp-json/wc/store/v1/products?per_page=10",
            shop.Name,
            search,
            cancellationToken);

        return reader.ReadAll<WooCommerceProduct>(shop.Name, products, SourceJson.SnakeCase, ToOffer);
    }

    /// <summary>Works out the real price.</summary>
    /// <param name="prices">The price in the smallest unit of the currency.</param>
    /// <returns>The price in the currency itself: <c>7499000</c> with two decimals is 74,990.</returns>
    private static decimal ToPrice(WooCommercePrices prices) =>
        decimal.Parse(prices.Price, NumberStyles.None, CultureInfo.InvariantCulture)
        / (decimal)Math.Pow(10, prices.CurrencyMinorUnit);

    /// <summary>Turns a product into an offer.</summary>
    /// <param name="product">The product.</param>
    /// <returns>The offer. Its category is the product's first one, or empty.</returns>
    private Offer ToOffer(WooCommerceProduct product) => new(
        shop.Name,
        WebUtility.HtmlDecode(product.Name),
        WebUtility.HtmlDecode(product.Categories.FirstOrDefault()?.Name ?? string.Empty),
        ToPrice(product.Prices),
        product.Prices.CurrencyCode.ToUpperInvariant(),
        product.IsInStock,
        new Uri(shop.Website, product.Permalink));
}
