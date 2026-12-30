using System.Text.Json;

namespace ShopApiAggregator.Infrastructure.Shops.Shopify;

/// <summary>The results of a search by type.</summary>
/// <param name="Products">The products, not yet read, because each may be broken on its own.</param>
internal sealed record ShopifyResults(IReadOnlyList<JsonElement> Products);
