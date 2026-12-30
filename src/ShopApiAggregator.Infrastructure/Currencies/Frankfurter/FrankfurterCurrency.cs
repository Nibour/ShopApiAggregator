namespace ShopApiAggregator.Infrastructure.Currencies.Frankfurter;

/// <summary>Something Frankfurter has rates for.</summary>
/// <param name="IsoCode">The code.</param>
/// <param name="Name">The name.</param>
/// <param name="Type">What it is: <c>currency</c>, <c>crypto</c> or <c>metal</c>.</param>
internal sealed record FrankfurterCurrency(string IsoCode, string Name, string Type);
