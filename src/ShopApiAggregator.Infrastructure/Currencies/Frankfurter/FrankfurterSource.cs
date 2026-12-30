using Refit;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Domain.Currencies;

namespace ShopApiAggregator.Infrastructure.Currencies.Frankfurter;

/// <summary>Gets exchange rates and currencies from Frankfurter.</summary>
/// <param name="clients">Creates the HTTP client.</param>
internal sealed class FrankfurterSource(IHttpClientFactory clients) : IExchangeRateSource
{
    /// <summary>The name of the source, which is also the name of its HTTP client.</summary>
    public const string ApiName = "Frankfurter";

    /// <summary>The currency all rates are against.</summary>
    private const string BaseCurrency = "EUR";

    /// <summary>The type Frankfurter gives to real currencies.</summary>
    private const string CurrencyType = "currency";

    /// <inheritdoc/>
    public string Name => ApiName;

    /// <inheritdoc/>
    /// <exception cref="InvalidDataException">The answer contains no usable rate.</exception>
    /// <remarks>An answer without rates is an error, because it would otherwise be reused for hours.</remarks>
    public async Task<ExchangeRates> GetRatesAsync(CancellationToken cancellationToken)
    {
        using var client = clients.CreateClient(ApiName);
        var answer = await CreateApi(client).GetRatesAsync(cancellationToken);
        var rates = new Dictionary<string, decimal> { [BaseCurrency] = 1 };

        foreach (var rate in answer.Where(rate => rate.Rate > 0))
        {
            rates[rate.Quote.ToUpperInvariant()] = rate.Rate;
        }

        return rates.Count > 1
            ? new ExchangeRates(rates)
            : throw new InvalidDataException($"{ApiName} sent no exchange rates.");
    }

    /// <inheritdoc/>
    /// <exception cref="InvalidDataException">The answer contains no currency.</exception>
    /// <remarks>An answer without currencies is an error, because users could then choose none for hours.</remarks>
    public async Task<IReadOnlyList<Currency>> GetCurrenciesAsync(CancellationToken cancellationToken)
    {
        using var client = clients.CreateClient(ApiName);
        var answer = await CreateApi(client).GetCurrenciesAsync(cancellationToken);
        var currencies = answer
            .Where(currency => currency.Type == CurrencyType)
            .Select(currency => new Currency(currency.IsoCode.ToUpperInvariant(), currency.Name))
            .ToList();

        return currencies.Count > 0
            ? currencies
            : throw new InvalidDataException($"{ApiName} sent no currencies.");
    }

    /// <summary>Creates the typed client.</summary>
    /// <param name="client">The HTTP client it uses.</param>
    /// <returns>The typed client.</returns>
    private static IFrankfurterApi CreateApi(HttpClient client) =>
        RestService.ForGenerated<IFrankfurterApi>(client, FrankfurterJson.Default);
}
