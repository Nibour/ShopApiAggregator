using System.Globalization;
using System.Net;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Domain.Offers;
using ShopApiAggregator.Infrastructure.Http;

namespace ShopApiAggregator.Infrastructure.Shops.WooCommerce;

/// <summary>Searches the shops that run on WooCommerce.</summary>
/// <param name="api">Sends the search to the shop.</param>
/// <param name="reader">Reads the products.</param>
internal sealed class WooCommerceConnector(IWooCommerceApi api, ProductReader reader) : IShopConnector
{
    /// <inheritdoc/>
    public ShopKind Kind => ShopKind.WooCommerce;

    /// <inheritdoc/>
    /// <remarks>
    /// The address of the shop may end with a slash or not. WooCommerce gives prices in the smallest unit of the
    /// currency: <c>7499000</c> with two decimals is 74,990. The category is the product's first one, or empty.
    /// </remarks>
    public async Task<IReadOnlyList<Offer>> SearchAsync(
        Shop shop, string search, CancellationToken cancellationToken)
    {
        var products = await api.SearchProductsAsync(
            $"{shop.Website.AbsoluteUri.TrimEnd('/')}/wp-json/wc/store/v1/products?per_page=10",
            shop.Name,
            search,
            cancellationToken);

        return reader.ReadAll<WooCommerceProduct>(
            shop.Name,
            products,
            SourceJson.SnakeCase,
            product => new Offer(
                shop.Name,
                WebUtility.HtmlDecode(product.Name),
                WebUtility.HtmlDecode(product.Categories.FirstOrDefault()?.Name ?? string.Empty),
                decimal.Parse(product.Prices.Price, NumberStyles.None, CultureInfo.InvariantCulture)
                    / (decimal)Math.Pow(10, product.Prices.CurrencyMinorUnit),
                product.Prices.CurrencyCode.ToUpperInvariant(),
                product.IsInStock,
                new Uri(shop.Website, product.Permalink)));
    }
}
