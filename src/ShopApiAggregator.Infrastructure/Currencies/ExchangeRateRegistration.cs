using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Application;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Infrastructure.Currencies.Frankfurter;
using ShopApiAggregator.Infrastructure.Http;

namespace ShopApiAggregator.Infrastructure.Currencies;

/// <summary>Registers the source of the exchange rates.</summary>
internal static class ExchangeRateRegistration
{
    /// <summary>Adds Frankfurter with its settings and HTTP client.</summary>
    /// <param name="services">The services to add to.</param>
    /// <returns>The same services.</returns>
    public static IServiceCollection AddExchangeRates(this IServiceCollection services)
    {
        services.AddOptions<ExchangeRateSettings>()
            .BindConfiguration(ExchangeRateSettings.SectionName)
            .Validate(
                rates => SettingsValidation.IsWebAddress(rates.Address),
                $"{ExchangeRateSettings.SectionName}:{nameof(ExchangeRateSettings.Address)} must be a complete web address.")
            .ValidateOnStart();
        services.AddSourceHttpClient(
            FrankfurterSource.ApiName,
            provider => provider.GetRequiredService<IOptions<ExchangeRateSettings>>().Value.Address);
        services.AddSingleton<IExchangeRateSource, FrankfurterSource>();

        return services;
    }
}
