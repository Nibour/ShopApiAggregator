namespace ShopApiAggregator.Domain.Offers;

/// <summary>A product for sale in a shop, as the shop describes it.</summary>
/// <param name="Shop">The name of the shop.</param>
/// <param name="Name">The product's name.</param>
/// <param name="Category">The shop's own name for the product's category, or empty if it has none.</param>
/// <param name="Price">The price the shop asks.</param>
/// <param name="Currency">The upper-case code of the currency the price is in.</param>
/// <param name="InStock">Whether the product is in stock.</param>
/// <param name="Url">The address of the product's page.</param>
public sealed record Offer(
    string Shop,
    string Name,
    string Category,
    decimal Price,
    string Currency,
    bool InStock,
    Uri Url);
