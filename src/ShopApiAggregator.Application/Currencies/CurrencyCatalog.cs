using Microsoft.Extensions.Options;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Domain.Currencies;

namespace ShopApiAggregator.Application.Currencies;

/// <summary>Knows which currencies users can choose.</summary>
/// <param name="source">Provides the currencies.</param>
/// <param name="gateway">Gets the data from the external API.</param>
/// <param name="lifetimes">How long the data may be reused.</param>
public sealed class CurrencyCatalog(
    IExchangeRateSource source,
    ISourceGateway gateway,
    IOptions<CacheLifetimes> lifetimes)
{
    /// <summary>The code of the currency used when the user doesn't choose one.</summary>
    public const string DefaultCode = "EUR";

    /// <summary>Gets the currencies users can choose.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The currencies sorted by code, or <see langword="null"/> if the list is unavailable.</returns>
    public async Task<IReadOnlyList<Currency>?> GetAsync(CancellationToken cancellationToken)
    {
        var currencies = await gateway.GetAsync(
            source.Name,
            "currencies",
            lifetimes.Value.Currencies,
            source.GetCurrenciesAsync,
            cancellationToken);

        return currencies?.OrderBy(currency => currency.Code, StringComparer.Ordinal).ToList();
    }

    /// <summary>Checks whether a user can choose a currency.</summary>
    /// <param name="code">The currency code, in any letter case.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns><see langword="true"/> if the currency can be chosen.</returns>
    /// <remarks>
    /// Without the list, every code is accepted: the offers are still useful without converted prices.
    /// The default currency never needs the list.
    /// </remarks>
    public async Task<bool> IsAcceptedAsync(string code, CancellationToken cancellationToken)
    {
        if (code.Equals(DefaultCode, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var currencies = await GetAsync(cancellationToken);

        return currencies?.Any(currency => currency.Code.Equals(code, StringComparison.OrdinalIgnoreCase)) ?? true;
    }
}
