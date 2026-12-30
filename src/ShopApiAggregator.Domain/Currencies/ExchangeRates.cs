namespace ShopApiAggregator.Domain.Currencies;

/// <summary>Exchange rates, used to compare prices in different currencies.</summary>
/// <param name="PerEuro">How much one euro is worth in each currency, by upper-case currency code.</param>
public sealed record ExchangeRates(IReadOnlyDictionary<string, decimal> PerEuro)
{
    /// <summary>Gets an instance without any rates, for when none are available.</summary>
    public static ExchangeRates None { get; } = new(new Dictionary<string, decimal>());

    /// <summary>Converts an amount to another currency, rounded to two decimals.</summary>
    /// <param name="amount">The amount to convert.</param>
    /// <param name="from">The upper-case code of the currency the amount is in.</param>
    /// <param name="to">The upper-case code of the currency to convert to.</param>
    /// <returns>The converted amount, or <see langword="null"/> if a rate is missing.</returns>
    /// <remarks>An amount already in the requested currency needs no rate and is returned unchanged.</remarks>
    public decimal? Convert(decimal amount, string from, string to)
    {
        if (from == to)
        {
            return amount;
        }

        if (!PerEuro.TryGetValue(from, out var fromRate) || !PerEuro.TryGetValue(to, out var toRate))
        {
            return null;
        }

        return Math.Round(amount / fromRate * toRate, 2, MidpointRounding.AwayFromZero);
    }
}
