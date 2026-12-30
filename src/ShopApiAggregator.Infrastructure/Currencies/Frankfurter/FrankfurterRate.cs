namespace ShopApiAggregator.Infrastructure.Currencies.Frankfurter;

/// <summary>An exchange rate.</summary>
/// <param name="Quote">The code of the currency.</param>
/// <param name="Rate">How much one euro is worth in it.</param>
internal sealed record FrankfurterRate(string Quote, decimal Rate);
