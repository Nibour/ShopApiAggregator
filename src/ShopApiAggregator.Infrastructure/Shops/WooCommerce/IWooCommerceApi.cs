using System.Text.Json;
using Refit;

namespace ShopApiAggregator.Infrastructure.Shops.WooCommerce;

/// <summary>The search every WooCommerce shop offers.</summary>
internal interface IWooCommerceApi
{
    /// <summary>Searches for products.</summary>
    /// <param name="search">The text to search for.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>At most ten products, not yet read, because each may be broken on its own.</returns>
    [Get("/wp-json/wc/store/v1/products?per_page=10")]
    Task<IReadOnlyList<JsonElement>> SearchProductsAsync(string search, CancellationToken cancellationToken);
}
