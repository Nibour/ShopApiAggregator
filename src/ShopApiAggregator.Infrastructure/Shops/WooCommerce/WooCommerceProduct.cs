namespace ShopApiAggregator.Infrastructure.Shops.WooCommerce;

/// <summary>A product in a WooCommerce shop.</summary>
/// <param name="Name">The name, with HTML codes such as <c>&amp;#8211;</c>.</param>
/// <param name="Permalink">The link to the product.</param>
/// <param name="IsInStock">Whether it is in stock.</param>
/// <param name="Prices">The price and its currency.</param>
/// <param name="Categories">The categories, which can be empty.</param>
internal sealed record WooCommerceProduct(
    string Name,
    string Permalink,
    bool IsInStock,
    WooCommercePrices Prices,
    IReadOnlyList<WooCommerceCategory> Categories);
