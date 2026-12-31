using Refit;
using ShopApiAggregator.Infrastructure.Http;

namespace ShopApiAggregator.Infrastructure.Shops.Shopify;

/// <summary>The search every Shopify shop offers.</summary>
internal interface IShopifyApi
{
    /// <summary>Searches for products.</summary>
    /// <param name="address">The complete address of the shop's search.</param>
    /// <param name="shop">The name of the shop, for the statistics.</param>
    /// <param name="search">The text to search for.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The products the shop found.</returns>
    [Get("")]
    Task<ShopifySearchResponse> SearchProductsAsync(
        [Url] string address,
        [Property(StatisticsHandler.Source)] string shop,
        [AliasAs("q")] string search,
        CancellationToken cancellationToken);
}
