namespace ShopApiAggregator.Domain.Currencies;

/// <summary>Exchange rates, used to compare prices in different currencies.</summary>
/// <remarks>Currency codes are matched without regard to case.</remarks>
/// <param name="Rates">How much one unit of a shared base currency is worth in each currency, by currency code.</param>
public sealed record ExchangeRates(IReadOnlyDictionary<string, decimal> Rates)
{
    /// <summary>Gets how much one unit of a shared base currency is worth in each currency, by currency code.</summary>
    public IReadOnlyDictionary<string, decimal> Rates { get; } =
        new Dictionary<string, decimal>(Rates, StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets an instance without any rates, for when none are available.</summary>
    public static ExchangeRates None { get; } = new(new Dictionary<string, decimal>());

    /// <summary>Converts an amount to another currency, rounded to two decimals.</summary>
    /// <param name="amount">The amount to convert.</param>
    /// <param name="from">The code of the currency the amount is in.</param>
    /// <param name="to">The code of the currency to convert to.</param>
    /// <returns>The converted amount, or <see langword="null"/> if a rate is missing or the result is too large.</returns>
    /// <remarks>An amount already in the requested currency needs no rate and is returned unchanged.</remarks>
    public decimal? Convert(decimal amount, string from, string to)
    {
        if (string.Equals(from, to, StringComparison.OrdinalIgnoreCase))
        {
            return amount;
        }

        if (!Rates.TryGetValue(from, out var fromRate) || !Rates.TryGetValue(to, out var toRate))
        {
            return null;
        }

        try
        {
            return Math.Round(amount / fromRate * toRate, 2, MidpointRounding.AwayFromZero);
        }
        catch (OverflowException)
        {
            return null;
        }
    }
}
