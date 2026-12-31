using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Refit;
using ShopApiAggregator.Application.Settings;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Infrastructure.Currencies.Frankfurter;
using ShopApiAggregator.Infrastructure.Http;

namespace ShopApiAggregator.Infrastructure.Currencies;

/// <summary>Registers the source of the exchange rates.</summary>
internal static class ExchangeRateRegistration
{
    /// <summary>Adds Frankfurter with its settings and Refit client.</summary>
    /// <param name="services">The services to add to.</param>
    /// <param name="configuration">The settings, from which the timeouts and the retry are read.</param>
    /// <returns>The same services.</returns>
    /// <remarks>The source is transient, because a singleton would hold on to its HTTP client forever.</remarks>
    public static IServiceCollection AddExchangeRates(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSettings<ExchangeRateSettings>();
        services.AddRefitGeneratedClient<IFrankfurterApi>(
                new RefitSettings(new SystemTextJsonContentSerializer(SourceJson.SnakeCase)), FrankfurterSource.ApiName)
            .ConfigureHttpClient((provider, http) =>
                http.BaseAddress = provider.GetRequiredService<IOptions<ExchangeRateSettings>>().Value.Address)
            .AddSourceHandlers(configuration);
        services.AddTransient<IExchangeRateSource, FrankfurterSource>();

        return services;
    }
}
