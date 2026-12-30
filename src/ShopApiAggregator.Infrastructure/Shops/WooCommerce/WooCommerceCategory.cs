namespace ShopApiAggregator.Infrastructure.Shops.WooCommerce;

/// <summary>A category of a WooCommerce product.</summary>
/// <param name="Name">The name, with HTML codes such as <c>&amp;amp;</c>.</param>
internal sealed record WooCommerceCategory(string Name);
