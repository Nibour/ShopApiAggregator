namespace ShopApiAggregator.Infrastructure.Shops.Shopify;

/// <summary>Everything a search found.</summary>
/// <param name="Results">The results by type.</param>
internal sealed record ShopifyResources(ShopifyResults Results);
