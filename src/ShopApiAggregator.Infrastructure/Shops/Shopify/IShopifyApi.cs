using Refit;

namespace ShopApiAggregator.Infrastructure.Shops.Shopify;

/// <summary>The search every Shopify shop offers.</summary>
internal interface IShopifyApi
{
    /// <summary>Searches for products.</summary>
    /// <param name="search">The text to search for.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>At most ten products.</returns>
    [Get("/search/suggest.json?resources[type]=product&resources[limit]=10")]
    Task<ShopifySearchResponse> SearchProductsAsync([AliasAs("q")] string search, CancellationToken cancellationToken);
}
