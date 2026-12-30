using Refit;

namespace ShopApiAggregator.Infrastructure.Currencies.Frankfurter;

/// <summary>The Frankfurter API, version 2.</summary>
internal interface IFrankfurterApi
{
    /// <summary>Gets the latest rates against the euro.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>One rate for each currency.</returns>
    [Get("/v2/rates?base=EUR")]
    Task<IReadOnlyList<FrankfurterRate>> GetRatesAsync(CancellationToken cancellationToken);

    /// <summary>Gets everything there are rates for.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The currencies, including cryptocurrencies and metals.</returns>
    [Get("/v2/currencies")]
    Task<IReadOnlyList<FrankfurterCurrency>> GetCurrenciesAsync(CancellationToken cancellationToken);
}
