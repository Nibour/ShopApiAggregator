namespace ShopApiAggregator.Infrastructure.Shops.Shopify;

/// <summary>A product in a Shopify shop.</summary>
/// <param name="Title">The name.</param>
/// <param name="Type">The category.</param>
/// <param name="Price">The price as text, such as <c>114837.00</c>.</param>
/// <param name="Available">Whether it is in stock.</param>
/// <param name="Url">The link to the product, without the shop's address.</param>
internal sealed record ShopifyProduct(string Title, string Type, string Price, bool Available, string Url);
