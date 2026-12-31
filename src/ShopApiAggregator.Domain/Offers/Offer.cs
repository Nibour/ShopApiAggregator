namespace ShopApiAggregator.Domain.Offers;

/// <summary>A product for sale in a shop, as the shop describes it.</summary>
/// <param name="Shop">The name of the shop.</param>
/// <param name="Name">The product's name.</param>
/// <param name="Category">The shop's own name for the product's category, or empty if it has none.</param>
/// <param name="Price">The price the shop asks, above zero.</param>
/// <param name="Currency">The code of the currency the price is in.</param>
/// <param name="InStock">Whether the product is in stock.</param>
/// <param name="Url">The address of the product's page.</param>
public sealed record Offer(
    string Shop,
    string Name,
    string Category,
    decimal Price,
    string Currency,
    bool InStock,
    Uri Url)
{
    /// <summary>Gets the price the shop asks, above zero.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The price is zero or less.</exception>
    /// <remarks>
    /// Shops use a price of zero for "call for price". Listed as an offer, it would wrongly be the cheapest one.
    /// </remarks>
    public decimal Price { get; } =
        Price > 0 ? Price : throw new ArgumentOutOfRangeException(nameof(Price), $"'{Name}' has no price.");
}
