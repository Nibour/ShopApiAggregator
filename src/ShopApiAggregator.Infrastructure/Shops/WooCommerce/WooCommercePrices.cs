namespace ShopApiAggregator.Infrastructure.Shops.WooCommerce;

/// <summary>The price of a WooCommerce product.</summary>
/// <param name="Price">The price as text, in the smallest unit of the currency, such as cents.</param>
/// <param name="CurrencyCode">The code of the currency.</param>
/// <param name="CurrencyMinorUnit">The number of decimals the currency has.</param>
internal sealed record WooCommercePrices(string Price, string CurrencyCode, int CurrencyMinorUnit);
