namespace ShopApiAggregator.Infrastructure.Shops.Shopify;

/// <summary>Shopify's answer to a search.</summary>
/// <param name="Resources">Everything that was found.</param>
internal sealed record ShopifySearchResponse(ShopifyResources Resources);
