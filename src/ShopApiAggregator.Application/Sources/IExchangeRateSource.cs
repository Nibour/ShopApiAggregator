using ShopApiAggregator.Domain.Currencies;

namespace ShopApiAggregator.Application.Sources;

/// <summary>Gets exchange rates and currencies from an external API.</summary>
/// <remarks>Its methods throw when the API can't be reached or gives an unusable answer.</remarks>
public interface IExchangeRateSource
{
    /// <summary>Gets the name that identifies the external API.</summary>
    string Name { get; }

    /// <summary>Gets the current exchange rates for all currencies.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The exchange rates.</returns>
    Task<ExchangeRates> GetRatesAsync(CancellationToken cancellationToken);

    /// <summary>Gets the currencies that have exchange rates.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The currencies, in no particular order.</returns>
    Task<IReadOnlyList<Currency>> GetCurrenciesAsync(CancellationToken cancellationToken);
}
