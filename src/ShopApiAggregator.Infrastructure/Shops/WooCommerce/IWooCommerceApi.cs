using System.Text.Json;
using Refit;
using ShopApiAggregator.Infrastructure.Http;

namespace ShopApiAggregator.Infrastructure.Shops.WooCommerce;

/// <summary>The search every WooCommerce shop offers.</summary>
internal interface IWooCommerceApi
{
    /// <summary>Searches for products.</summary>
    /// <param name="address">The complete address of the shop's search.</param>
    /// <param name="shop">The name of the shop, for the statistics.</param>
    /// <param name="search">The text to search for.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The products the shop found, not yet read, because each may be broken on its own.</returns>
    [Get("")]
    Task<IReadOnlyList<JsonElement>> SearchProductsAsync(
        [Url] string address,
        [Property(StatisticsHandler.Source)] string shop,
        string search,
        CancellationToken cancellationToken);
}
